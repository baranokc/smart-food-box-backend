using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.Extensions;

namespace SmartFoodBox.Api.Controllers;

[Authorize]
[ApiController]
[Route("api")]
public class AlertsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AlertsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("boxes/{deviceCode}/alerts")]
    public async Task<IActionResult> GetAlerts(
        string deviceCode,
        [FromQuery] bool unreadOnly = false,
        CancellationToken ct = default)
    {
        var userId = User.GetRequiredUserId();
        if (!await _db.UserOwnsBoxAsync(userId, deviceCode, ct))
            return NotFound(new { error = $"Box '{deviceCode}' not found." });

        var query = _db.Alerts
            .AsNoTracking()
            .Where(a => a.Box!.DeviceCode == deviceCode);

        if (unreadOnly)
        {
            query = query.Where(a => !a.IsRead);
        }

        var alerts = await query
            .OrderByDescending(a => a.CreatedAt)
            .Take(100)
            .Select(a => new
            {
                a.Id,
                a.Message,
                a.Severity,
                SensorType = a.Sensor != null ? a.Sensor.SensorType : null,
                a.AlertRuleId,
                RuleType = a.AlertRule != null ? a.AlertRule.RuleType : null,
                a.IsRead,
                a.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(alerts);
    }

    [HttpPatch("alerts/{id:long}/read")]
    public async Task<IActionResult> MarkAsRead(long id, CancellationToken ct)
    {
        var userId = User.GetRequiredUserId();
        var alert = await _db.Alerts.FirstOrDefaultAsync(a => a.Id == id && a.Box!.UserId == userId, ct);
        if (alert is null) return NotFound();

        var now = DateTime.UtcNow;
        alert.IsRead = true;

        await _db.Notifications
            .Where(n => n.AlertId == id && n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now), ct);

        await _db.SaveChangesAsync(ct);

        return Ok(new { alert.Id, alert.IsRead });
    }

    [HttpPatch("boxes/{deviceCode}/alerts/read")]
    public async Task<IActionResult> MarkAllAsRead(string deviceCode, CancellationToken ct)
    {
        var userId = User.GetRequiredUserId();
        var boxId = await _db.FoodBoxes
            .OwnedBy(userId)
            .Where(b => b.DeviceCode == deviceCode)
            .Select(b => (Guid?)b.Id)
            .FirstOrDefaultAsync(ct);

        if (boxId is null) return NotFound(new { error = $"Box '{deviceCode}' not found." });

        var now = DateTime.UtcNow;

        await _db.Notifications
            .Where(n => n.Alert != null && n.Alert.BoxId == boxId && n.ReadAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now), ct);

        var updated = await _db.Alerts
            .Where(a => a.BoxId == boxId && !a.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.IsRead, true), ct);

        return Ok(new { markedAsRead = updated });
    }
}
