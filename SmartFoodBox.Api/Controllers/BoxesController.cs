using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.Extensions;
using SmartFoodBox.Api.Entities;
using SmartFoodBox.Api.Services;

namespace SmartFoodBox.Api.Controllers;

public record CreateBoxDto(string Name, string DeviceCode, string? SerialNumber, string? MacAddress);

[Authorize]
[ApiController]
[Route("api/boxes")]
public class BoxesController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly TimeSpan _offlineAfter;

    public BoxesController(AppDbContext db, IConfiguration config)
    {
        _db = db;
        _offlineAfter = TimeSpan.FromSeconds(config.GetValue("TelemetrySettings:OfflineAfterSeconds", 120));
    }

    [HttpGet]
    public async Task<IActionResult> GetAllBoxes(CancellationToken ct)
    {
        var userId = User.GetRequiredUserId();
        var onlineSince = DateTime.UtcNow - _offlineAfter;

        var boxes = await _db.FoodBoxes
            .AsNoTracking()
            .Where(b => b.UserId == userId)
            .Select(b => new
            {
                b.Id,
                b.Name,
                b.DeviceCode,
                // A powered-off box cannot report itself offline, so derive the status from its last message
                ConnectionStatus = b.LastSeenAt >= onlineSince ? "Online" : "Offline",
                b.BatteryLevel,
                b.LastSeenAt,
                b.IsLidOpen,
                b.LidOpenedAt,
                // Latest load-cell reading in grams (null until the box reports weight)
                Weight = b.Sensors
                    .Where(s => s.SensorType == SensorTypes.Weight)
                    .SelectMany(s => s.Readings)
                    .OrderByDescending(r => r.RecordedAt)
                    .Select(r => (double?)r.Value)
                    .FirstOrDefault(),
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
        var userId = User.GetRequiredUserId();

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
            UserId = userId,
            Name = dto.Name.Trim(),
            DeviceCode = dto.DeviceCode.Trim(),
            SerialNumber = dto.SerialNumber ?? $"SFB-{Random.Shared.Next(1000, 9999)}",
            MacAddress = dto.MacAddress ?? "00:00:00:00:00:00",
            CreatedAt = now
        };

        _db.FoodBoxes.Add(box);
        BoxProvisioning.ProvisionNewBox(_db, box, now);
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
        var userId = User.GetRequiredUserId();
        if (!await _db.UserOwnsBoxAsync(userId, deviceCode, ct))
            return NotFound(new { error = $"Box '{deviceCode}' not found." });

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
}