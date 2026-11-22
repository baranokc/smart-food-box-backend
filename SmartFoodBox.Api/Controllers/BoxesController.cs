using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.Entities;

namespace SmartFoodBox.Api.Controllers;

public record CreateBoxDto(string Name, string DeviceCode, string? SerialNumber, string? MacAddress);

[Authorize]
[ApiController]
[Route("api/boxes")]
public class BoxesController : ControllerBase
{
    private readonly AppDbContext _db;

    public BoxesController(AppDbContext db)
    {
        _db = db;
    }

    private Guid? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    [HttpGet]
    public async Task<IActionResult> GetAllBoxes(CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        var boxes = await _db.FoodBoxes
            .AsNoTracking()
            .Where(b => b.UserId == userId.Value)
            .Select(b => new
            {
                b.Id,
                b.Name,
                b.DeviceCode,
                b.ConnectionStatus,
                b.BatteryLevel,
                b.LastSeenAt,
                Sensors = b.Sensors.Select(s => new
                {
                    s.Id,
                    s.SensorType,
                    s.Unit,
                    LatestReading = s.Readings
                        .OrderByDescending(r => r.RecordedAt)
                        .Select(r => new { r.Value, r.Status, r.RecordedAt })
                        .FirstOrDefault()
                })
            })
            .ToListAsync(ct);

        return Ok(boxes);
    }

    [HttpPost]
    public async Task<IActionResult> CreateBox([FromBody] CreateBoxDto dto, CancellationToken ct)
    {
        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        if (string.IsNullOrWhiteSpace(dto.Name) || string.IsNullOrWhiteSpace(dto.DeviceCode))
            return BadRequest(new { error = "Name and DeviceCode are required." });

        bool codeExists = await _db.FoodBoxes.AnyAsync(
            b => b.DeviceCode.ToLower() == dto.DeviceCode.Trim().ToLower(), ct);

        if (codeExists)
            return Conflict(new { error = $"DeviceCode '{dto.DeviceCode}' is already registered." });

        var boxId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        var box = new FoodBox
        {
            Id = boxId,
            UserId = userId.Value,
            Name = dto.Name.Trim(),
            DeviceCode = dto.DeviceCode.Trim(),
            SerialNumber = dto.SerialNumber ?? $"SFB-{Random.Shared.Next(1000, 9999)}",
            MacAddress = dto.MacAddress ?? "00:00:00:00:00:00",
            CreatedAt = now
        };

        var sensors = new[]
        {
            new Sensor { Id = Guid.NewGuid(), BoxId = boxId, SensorType = "Temperature", SerialNumber = $"TMP-{box.DeviceCode}", Unit = "°C", CreatedAt = now },
            new Sensor { Id = Guid.NewGuid(), BoxId = boxId, SensorType = "Humidity", SerialNumber = $"HUM-{box.DeviceCode}", Unit = "%", CreatedAt = now }
        };

        _db.FoodBoxes.Add(box);
        _db.Sensors.AddRange(sensors);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetAllBoxes), new { box.Id, box.Name, box.DeviceCode });
    }

    [HttpGet("{deviceCode}/readings")]
    public async Task<IActionResult> GetReadings(
        string deviceCode,
        [FromQuery] string? sensorType,
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
    {
        var query = _db.SensorReadings
            .AsNoTracking()
            .Where(r => r.Sensor!.Box!.DeviceCode == deviceCode);

        if (!string.IsNullOrWhiteSpace(sensorType))
        {
            query = query.Where(r => r.Sensor!.SensorType.ToLower() == sensorType.ToLower());
        }

        var readings = await query
            .OrderByDescending(r => r.RecordedAt)
            .Take(Math.Clamp(limit, 1, 500))
            .Select(r => new
            {
                r.Id,
                SensorType = r.Sensor!.SensorType,
                Unit = r.Sensor.Unit,
                r.Value,
                r.Status,
                r.RecordedAt
            })
            .ToListAsync(ct);

        return Ok(readings);
    }

    [HttpGet("{deviceCode}/alerts")]
    public async Task<IActionResult> GetAlerts(
        string deviceCode,
        [FromQuery] bool unreadOnly = false,
        CancellationToken ct = default)
    {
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
                a.IsRead,
                a.CreatedAt
            })
            .ToListAsync(ct);

        return Ok(alerts);
    }
}