using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.DTOs;
using SmartFoodBox.Api.Entities;

namespace SmartFoodBox.Api.Services;

public class TelemetryService
{
    // How long the lid may stay open before a "lid left open" alert is raised
    public static readonly TimeSpan LidOpenAlertThreshold = TimeSpan.FromMinutes(5);

    private readonly AppDbContext _db;

    public TelemetryService(AppDbContext db)
    {
        _db = db;
    }

    public async Task ProcessTelemetryAsync(string deviceCode, TelemetryPayloadDto dto, CancellationToken ct = default)
    {
        var box = await _db.FoodBoxes
            .Include(b => b.Sensors)
            .Include(b => b.AlertRules.Where(r => r.IsEnabled))
            .Include(b => b.FoodItems.Where(i => i.Status == "Fresh" || i.Status == "Risk"))
                .ThenInclude(i => i.Category)
            .FirstOrDefaultAsync(b => b.DeviceCode == deviceCode && b.IsActive, ct);

        if (box is null) return;

        var now = DateTime.UtcNow;
        var deltaHours = box.LastSeenAt.HasValue
            ? Math.Clamp((now - box.LastSeenAt.Value).TotalHours, 0, 24)
            : 0;

        box.LastSeenAt = now;
        box.ConnectionStatus = "Online";
        if (dto.BatteryLevel.HasValue)
            box.BatteryLevel = dto.BatteryLevel.Value;

        // 1. Temperature sensor reading and custom alert rules
        if (dto.Temperature.HasValue)
        {
            var tempSensor = BoxProvisioning.GetOrAddSensor(_db, box, SensorTypes.Temperature, now);
            var status = dto.Temperature.Value > 8.0 ? "Critical"
                       : dto.Temperature.Value > 4.5 ? "Warning" : "Normal";

            AddReading(tempSensor, dto.Temperature.Value, status, now);
            await EvaluateCustomRulesAsync(box, tempSensor.Id, dto.Temperature.Value, now, ct);
        }

        // 2. Humidity sensor reading and custom alert rules
        if (dto.Humidity.HasValue)
        {
            var humSensor = BoxProvisioning.GetOrAddSensor(_db, box, SensorTypes.Humidity, now);
            var status = dto.Humidity.Value > 92.0 || dto.Humidity.Value < 50.0 ? "Warning" : "Normal";

            AddReading(humSensor, dto.Humidity.Value, status, now);
            await EvaluateCustomRulesAsync(box, humSensor.Id, dto.Humidity.Value, now, ct);
        }

        // 3. Weight (load cell, grams) reading and custom alert rules, e.g. "Weight < 100" for low stock
        if (dto.Weight.HasValue)
        {
            var weightSensor = BoxProvisioning.GetOrAddSensor(_db, box, SensorTypes.Weight, now);

            AddReading(weightSensor, dto.Weight.Value, "Normal", now);
            await EvaluateCustomRulesAsync(box, weightSensor.Id, dto.Weight.Value, now, ct);
        }

        // 4. Lid state (1 = open, 0 = closed) and lid-left-open alert
        if (dto.LidOpen.HasValue)
        {
            await ProcessLidStateAsync(box, dto.LidOpen.Value, now, ct);
        }

        // 5. Biological spoilage and remaining shelf-life calculation for active items
        if (dto.Temperature.HasValue || dto.Humidity.HasValue)
        {
            await EvaluateFoodSpoilageAsync(box, dto.Temperature, dto.Humidity, deltaHours, now, ct);
        }

        await _db.SaveChangesAsync(ct);
    }

    private void AddReading(Sensor sensor, double value, string status, DateTime now)
    {
        _db.SensorReadings.Add(new SensorReading
        {
            SensorId = sensor.Id,
            Value = value,
            RecordedAt = now,
            Status = status
        });
    }

    private async Task ProcessLidStateAsync(FoodBox box, bool isOpen, DateTime now, CancellationToken ct)
    {
        var lidSensor = BoxProvisioning.GetOrAddSensor(_db, box, SensorTypes.Lid, now);

        if (isOpen)
        {
            // Keep the original opening time while the lid stays open
            if (!box.IsLidOpen || !box.LidOpenedAt.HasValue)
                box.LidOpenedAt = now;
        }
        else
        {
            box.LidOpenedAt = null;
        }

        box.IsLidOpen = isOpen;

        var openFor = isOpen ? now - box.LidOpenedAt!.Value : TimeSpan.Zero;
        var leftOpen = openFor >= LidOpenAlertThreshold;

        AddReading(lidSensor, isOpen ? 1 : 0, leftOpen ? "Warning" : "Normal", now);

        if (!leftOpen) return;

        // Raise at most one alert per opening
        var openedAt = box.LidOpenedAt!.Value;
        var alreadyAlerted = await _db.Alerts.AnyAsync(a =>
            a.BoxId == box.Id &&
            a.SensorId == lidSensor.Id &&
            a.CreatedAt >= openedAt, ct);

        if (alreadyAlerted) return;

        var alert = new Alert
        {
            BoxId = box.Id,
            SensorId = lidSensor.Id,
            Severity = "Medium",
            Message = $"The lid of {box.Name} has been open for {(int)openFor.TotalMinutes} minutes.",
            CreatedAt = now
        };

        _db.Alerts.Add(alert);
        _db.Notifications.Add(new Notification
        {
            UserId = box.UserId,
            Alert = alert,
            Title = "Lid Left Open",
            Message = alert.Message,
            Type = "Alert",
            CreatedAt = now
        });
    }

    private async Task EvaluateCustomRulesAsync(FoodBox box, Guid sensorId, double value, DateTime now, CancellationToken ct)
    {
        var rules = box.AlertRules.Where(r => r.SensorId == sensorId || r.SensorId == null);

        foreach (var rule in rules)
        {
            bool triggered = rule.ComparisonOperator switch
            {
                ">" => value > rule.ThresholdValue,
                ">=" => value >= rule.ThresholdValue,
                "<" => value < rule.ThresholdValue,
                "<=" => value <= rule.ThresholdValue,
                _ => false
            };

            if (!triggered) continue;

            // Avoid duplicate unread alerts for the same rule within 15 minutes
            var recentExists = await _db.Alerts.AnyAsync(a =>
                a.BoxId == box.Id &&
                a.AlertRuleId == rule.Id &&
                !a.IsRead &&
                a.CreatedAt > now.AddMinutes(-15), ct);

            if (recentExists) continue;

            var alert = new Alert
            {
                BoxId = box.Id,
                SensorId = sensorId,
                AlertRuleId = rule.Id,
                Severity = "High",
                Message = $"Rule '{rule.RuleType}' triggered on {box.Name}: reading {value:F1} {rule.ComparisonOperator} {rule.ThresholdValue:F1}",
                CreatedAt = now
            };

            _db.Alerts.Add(alert);
            _db.Notifications.Add(new Notification
            {
                UserId = box.UserId,
                Alert = alert,
                Title = "Box Threshold Alert",
                Message = alert.Message,
                Type = "Alert",
                CreatedAt = now
            });
        }
    }

    private async Task EvaluateFoodSpoilageAsync(FoodBox box, double? temp, double? rh, double deltaHours, DateTime now, CancellationToken ct)
    {
        foreach (var item in box.FoodItems)
        {
            if (item.Category is null) continue;
            var cat = item.Category;

            // The gap since the last message can predate the item; only charge the time it was in the box
            var exposureHours = Math.Clamp((now - item.StoredAt).TotalHours, 0, deltaHours);

            bool outsideSafeTemp = temp.HasValue && (temp.Value < cat.MinSafeTemp || temp.Value > cat.MaxSafeTemp);
            bool outsideSafeRh = rh.HasValue && (rh.Value < cat.MinSafeRh || rh.Value > cat.MaxSafeRh);

            // Apply cumulative shelf-life loss when outside safe storage ranges
            if ((outsideSafeTemp || outsideSafeRh) && exposureHours > 0)
            {
                var multiplier = cat.HourlyLossMultiplier;
                // Spoilage accelerates sharply for dry grains/seeds when RH > 65%
                if (cat.Name.Contains("Dry") && rh.HasValue && rh.Value > 65.0)
                    multiplier *= 2.0;

                item.AccumulatedShelfLifeLossHours += exposureHours * multiplier;
            }

            // Critical alarm trigger evaluation
            bool tempAlarm = temp.HasValue && temp.Value > cat.TempAlarmTrigger;
            bool rhAlarm = rh.HasValue && (rh.Value > cat.HighRhAlarmTrigger || (cat.LowRhAlarmTrigger.HasValue && rh.Value < cat.LowRhAlarmTrigger.Value));

            if (tempAlarm || rhAlarm)
            {
                item.AlarmExposureHours += exposureHours;

                if (item.AlarmExposureHours >= cat.SpoilageBufferHours && item.Status != "Spoiled")
                {
                    item.Status = "Spoiled";
                    await CreateBioAlertAsync(box, $"CRITICAL: '{item.Name}' ({cat.Name}) exceeded safe tolerance for {cat.SpoilageBufferHours}h and is now marked Spoiled.", "High", now, ct);
                }
                else if (item.Status == "Fresh")
                {
                    item.Status = "Risk";
                    await CreateBioAlertAsync(box, $"RISK: '{item.Name}' ({cat.Name}) is exposed to unsafe storage conditions (Temp: {temp:F1}°C, RH: {rh:F0}%).", "Medium", now, ct);
                }
            }

            // Total remaining shelf-life evaluation
            var totalShelfHours = (item.ExpectedExpirationAt - item.StoredAt).TotalHours;
            var elapsedHours = (now - item.StoredAt).TotalHours;
            var remainingHours = totalShelfHours - elapsedHours - item.AccumulatedShelfLifeLossHours;

            if (remainingHours <= 0 && item.Status != "Spoiled")
            {
                item.Status = "Spoiled";
            }
            else if (remainingHours <= 24 && item.Status == "Fresh")
            {
                item.Status = "Risk";
            }
        }
    }

    private async Task CreateBioAlertAsync(FoodBox box, string message, string severity, DateTime now, CancellationToken ct)
    {
        var duplicate = await _db.Alerts.AnyAsync(a =>
            a.BoxId == box.Id && a.Message == message && a.CreatedAt > now.AddHours(-1), ct);

        if (duplicate) return;

        var alert = new Alert
        {
            BoxId = box.Id,
            Severity = severity,
            Message = message,
            CreatedAt = now
        };

        _db.Alerts.Add(alert);
        _db.Notifications.Add(new Notification
        {
            UserId = box.UserId,
            Alert = alert,
            Title = "Food Freshness Warning",
            Message = message,
            Type = "Alert",
            CreatedAt = now
        });
    }
}