using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.Extensions;
using SmartFoodBox.Api.Services;

namespace SmartFoodBox.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/boxes/{deviceCode}/analytics")]
public class AnalyticsController : ControllerBase
{
    private const int MaxRawReadings = 2000;
    private const int MaxReadingsForBuckets = 20000;

    private readonly AppDbContext _db;

    public AnalyticsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(
        string deviceCode,
        [FromQuery] int days = 30,
        CancellationToken ct = default)
    {
        var userId = User.GetRequiredUserId();
        var box = await _db.FoodBoxes
            .AsNoTracking()
            .OwnedBy(userId)
            .FirstOrDefaultAsync(b => b.DeviceCode == deviceCode, ct);

        if (box is null)
            return NotFound(new { error = $"Box '{deviceCode}' not found." });

        var periodDays = Math.Clamp(days, 1, 365);
        var now = DateTime.UtcNow;
        var since = now.AddDays(-periodDays);

        var consumptions = await _db.ConsumptionHistories
            .AsNoTracking()
            .Where(c => c.BoxId == box.Id && c.ConsumedAt >= since)
            .ToListAsync(ct);

        var wastes = await _db.FoodWasteLogs
            .AsNoTracking()
            .Where(w => w.BoxId == box.Id && w.LoggedAt >= since)
            .ToListAsync(ct);

        var items = await _db.FoodItems
            .AsNoTracking()
            .Where(i => i.BoxId == box.Id)
            .Select(i => new { i.Status, i.Quantity, i.ExpectedExpirationAt, i.AccumulatedShelfLifeLossHours })
            .ToListAsync(ct);

        var inventoryByStatus = items
            .GroupBy(i => FoodFreshness.Evaluate(
                i.Status, i.ExpectedExpirationAt, i.AccumulatedShelfLifeLossHours, now).Status)
            .Select(g => new
            {
                Status = g.Key,
                ItemCount = g.Count(),
                TotalQuantity = Math.Round(g.Sum(x => x.Quantity), 2)
            })
            .ToList();

        var totalConsumedQty = Math.Round(consumptions.Sum(c => c.ConsumedQuantity), 2);
        var totalWastedQty = Math.Round(wastes.Sum(w => w.WastedQuantity), 2);
        var totalTrackedQty = totalConsumedQty + totalWastedQty;

        var consumptionRate = totalTrackedQty > 0
            ? Math.Round((totalConsumedQty / totalTrackedQty) * 100.0, 1)
            : 100.0;

        var wasteByReason = wastes
            .GroupBy(w => w.Reason)
            .Select(g => new
            {
                Reason = g.Key,
                EventCount = g.Count(),
                TotalQuantity = Math.Round(g.Sum(x => x.WastedQuantity), 2)
            })
            .OrderByDescending(x => x.TotalQuantity)
            .ToList();

        return Ok(new
        {
            deviceCode = box.DeviceCode,
            periodDays,
            since,
            consumption = new
            {
                eventCount = consumptions.Count,
                totalQuantity = totalConsumedQty
            },
            waste = new
            {
                eventCount = wastes.Count,
                totalQuantity = totalWastedQty,
                byReason = wasteByReason
            },
            consumptionRatePercentage = consumptionRate,
            inventoryByStatus
        });
    }

    [HttpGet("readings")]
    public async Task<IActionResult> GetTimeSeriesReadings(
        string deviceCode,
        [FromQuery] string? sensorType,
        [FromQuery] int hours = 24,
        [FromQuery] int bucketMinutes = 0,
        CancellationToken ct = default)
    {
        var userId = User.GetRequiredUserId();
        if (!await _db.UserOwnsBoxAsync(userId, deviceCode, ct))
            return NotFound(new { error = $"Box '{deviceCode}' not found." });

        var lookbackHours = Math.Clamp(hours, 1, 720);
        var since = DateTime.UtcNow.AddHours(-lookbackHours);

        var query = _db.SensorReadings
            .AsNoTracking()
            .Where(r => r.Sensor!.Box!.DeviceCode == deviceCode && r.RecordedAt >= since);

        if (!string.IsNullOrWhiteSpace(sensorType))
        {
            var normalized = sensorType.Trim().ToLower();
            query = query.Where(r => r.Sensor!.SensorType.ToLower() == normalized);
        }

        // Keep the most recent readings when the window holds more than the limit, so charts
        // always include the latest data; the response stays in chronological order.
        var limit = bucketMinutes <= 0 ? MaxRawReadings : MaxReadingsForBuckets;

        var rawReadings = (await query
            .OrderByDescending(r => r.RecordedAt)
            .ThenByDescending(r => r.Id)
            .Take(limit)
            .Select(r => new
            {
                r.Id,
                SensorType = r.Sensor!.SensorType,
                Unit = r.Sensor.Unit,
                r.Value,
                r.Status,
                r.RecordedAt
            })
            .ToListAsync(ct))
            .OrderBy(r => r.RecordedAt)
            .ThenBy(r => r.Id)
            .ToList();

        if (bucketMinutes <= 0)
        {
            return Ok(rawReadings);
        }

        var step = Math.Clamp(bucketMinutes, 5, 1440);
        var bucketTicks = TimeSpan.FromMinutes(step).Ticks;

        var bucketed = rawReadings
            .GroupBy(r => new
            {
                r.SensorType,
                r.Unit,
                BucketStart = new DateTime((r.RecordedAt.Ticks / bucketTicks) * bucketTicks, DateTimeKind.Utc)
            })
            .Select(g => new
            {
                g.Key.SensorType,
                g.Key.Unit,
                Timestamp = g.Key.BucketStart,
                AverageValue = Math.Round(g.Average(x => x.Value), 2),
                MinValue = Math.Round(g.Min(x => x.Value), 2),
                MaxValue = Math.Round(g.Max(x => x.Value), 2),
                SampleCount = g.Count()
            })
            .OrderBy(x => x.Timestamp)
            .ToList();

        return Ok(bucketed);
    }
}