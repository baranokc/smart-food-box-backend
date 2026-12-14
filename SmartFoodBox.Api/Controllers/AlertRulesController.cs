using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.Extensions;
using SmartFoodBox.Api.DTOs;
using SmartFoodBox.Api.Entities;
using SmartFoodBox.Api.Services;
using Microsoft.AspNetCore.Authorization;

namespace SmartFoodBox.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class AlertRulesController : ControllerBase
{
    private static readonly string[] ValidOperators = [">", "<", ">=", "<="];
    private readonly AppDbContext _db;

    public AlertRulesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("boxes/{deviceCode}/alert-rules")]
    public async Task<IActionResult> GetRules(string deviceCode, CancellationToken ct)
    {
        var userId = User.GetRequiredUserId();
        var box = await _db.FoodBoxes
            .AsNoTracking()
            .OwnedBy(userId)
            .FirstOrDefaultAsync(b => b.DeviceCode == deviceCode, ct);

        if (box is null) return NotFound(new { error = $"Box '{deviceCode}' not found." });

        var rules = await _db.AlertRules
            .AsNoTracking()
            .Where(r => r.BoxId == box.Id)
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new
            {
                r.Id,
                SensorType = r.Sensor != null ? r.Sensor.SensorType : null,
                Unit = r.Sensor != null ? r.Sensor.Unit : null,
                r.RuleType,
                r.ThresholdValue,
                r.ComparisonOperator,
                r.IsEnabled,
                r.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(rules);
    }

    [HttpPost("boxes/{deviceCode}/alert-rules")]
    public async Task<IActionResult> CreateRule(
        string deviceCode,
        [FromBody] CreateAlertRuleDto dto,
        CancellationToken ct)
    {
        if (!ValidOperators.Contains(dto.ComparisonOperator))
            return BadRequest(new { error = "ComparisonOperator must be one of: >, <, >=, <=" });

        var userId = User.GetRequiredUserId();
        var box = await _db.FoodBoxes
            .Include(b => b.Sensors)
            .OwnedBy(userId)
            .FirstOrDefaultAsync(b => b.DeviceCode == deviceCode, ct);

        if (box is null) return NotFound(new { error = $"Box '{deviceCode}' not found." });

        if (string.IsNullOrWhiteSpace(dto.SensorType) || !SensorTypes.IsKnown(dto.SensorType))
            return BadRequest(new { error = $"SensorType must be one of: {string.Join(", ", SensorTypes.All)}" });

        // Boxes created before weight/lid support get the missing sensor on demand
        var sensor = BoxProvisioning.GetOrAddSensor(_db, box, dto.SensorType, DateTime.UtcNow);

        var rule = new AlertRule
        {
            Id = Guid.NewGuid(),
            BoxId = box.Id,
            SensorId = sensor.Id,
            RuleType = dto.RuleType,
            ThresholdValue = dto.ThresholdValue,
            ComparisonOperator = dto.ComparisonOperator,
            IsEnabled = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.AlertRules.Add(rule);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(
            nameof(GetRules),
            new { deviceCode },
            new
            {
                rule.Id,
                sensor.SensorType,
                sensor.Unit,
                rule.RuleType,
                rule.ThresholdValue,
                rule.ComparisonOperator,
                rule.IsEnabled,
                rule.CreatedAt
            });
    }

    [HttpPatch("alert-rules/{id:guid}")]
    public async Task<IActionResult> UpdateRule(
        Guid id,
        [FromBody] UpdateAlertRuleDto dto,
        CancellationToken ct)
    {
        var userId = User.GetRequiredUserId();
        var rule = await _db.AlertRules.FirstOrDefaultAsync(r => r.Id == id && r.Box!.UserId == userId, ct);
        if (rule is null) return NotFound();

        if (dto.ComparisonOperator is not null)
        {
            if (!ValidOperators.Contains(dto.ComparisonOperator))
                return BadRequest(new { error = "ComparisonOperator must be one of: >, <, >=, <=" });
            rule.ComparisonOperator = dto.ComparisonOperator;
        }

        if (dto.ThresholdValue.HasValue)
            rule.ThresholdValue = dto.ThresholdValue.Value;

        if (dto.IsEnabled.HasValue)
            rule.IsEnabled = dto.IsEnabled.Value;

        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            rule.Id,
            rule.RuleType,
            rule.ThresholdValue,
            rule.ComparisonOperator,
            rule.IsEnabled
        });
    }

    [HttpDelete("alert-rules/{id:guid}")]
    public async Task<IActionResult> DeleteRule(Guid id, CancellationToken ct)
    {
        var userId = User.GetRequiredUserId();
        var rule = await _db.AlertRules.FirstOrDefaultAsync(r => r.Id == id && r.Box!.UserId == userId, ct);
        if (rule is null) return NotFound();

        _db.AlertRules.Remove(rule);
        await _db.SaveChangesAsync(ct);

        return NoContent();
    }
}