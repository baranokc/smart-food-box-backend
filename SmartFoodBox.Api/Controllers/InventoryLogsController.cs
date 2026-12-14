using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.Extensions;
using SmartFoodBox.Api.DTOs;
using SmartFoodBox.Api.Entities;
using Microsoft.AspNetCore.Authorization;

namespace SmartFoodBox.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class InventoryLogsController : ControllerBase
{
    private readonly AppDbContext _db;

    public InventoryLogsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpPost("items/{id:guid}/consume")]
    public async Task<IActionResult> LogConsumption(
        Guid id,
        [FromBody] LogConsumptionDto dto,
        CancellationToken ct)
    {
        if (dto.ConsumedQuantity <= 0)
            return BadRequest(new { error = "ConsumedQuantity must be greater than 0." });

        var userId = User.GetRequiredUserId();
        var item = await _db.FoodItems.FirstOrDefaultAsync(i => i.Id == id && i.Box!.UserId == userId, ct);
        if (item is null) return NotFound(new { error = "Food item not found." });

        var log = new ConsumptionHistory
        {
            Id = Guid.NewGuid(),
            BoxId = item.BoxId,
            FoodItemId = item.Id,
            FoodName = item.Name,
            ConsumedQuantity = dto.ConsumedQuantity,
            QuantityUnit = item.QuantityUnit,
            ConsumedAt = DateTime.UtcNow
        };

        item.Quantity = Math.Max(0, item.Quantity - dto.ConsumedQuantity);
        if (item.Quantity == 0)
            item.Status = "Consumed";

        _db.ConsumptionHistories.Add(log);
        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            logId = log.Id,
            item.Id,
            item.Name,
            remainingQuantity = item.Quantity,
            item.QuantityUnit,
            item.Status,
            log.ConsumedAt
        });
    }

    [HttpPost("items/{id:guid}/waste")]
    public async Task<IActionResult> LogWaste(
        Guid id,
        [FromBody] LogWasteDto dto,
        CancellationToken ct)
    {
        if (dto.WastedQuantity <= 0)
            return BadRequest(new { error = "WastedQuantity must be greater than 0." });

        var userId = User.GetRequiredUserId();
        var item = await _db.FoodItems.FirstOrDefaultAsync(i => i.Id == id && i.Box!.UserId == userId, ct);
        if (item is null) return NotFound(new { error = "Food item not found." });

        var log = new FoodWasteLog
        {
            Id = Guid.NewGuid(),
            BoxId = item.BoxId,
            FoodItemId = item.Id,
            FoodName = item.Name,
            WastedQuantity = dto.WastedQuantity,
            QuantityUnit = item.QuantityUnit,
            Reason = string.IsNullOrWhiteSpace(dto.Reason) ? "Expired" : dto.Reason,
            LoggedAt = DateTime.UtcNow
        };

        item.Quantity = Math.Max(0, item.Quantity - dto.WastedQuantity);
        if (item.Quantity == 0)
            item.Status = "Spoiled";

        _db.FoodWasteLogs.Add(log);
        await _db.SaveChangesAsync(ct);

        return Ok(new
        {
            logId = log.Id,
            item.Id,
            item.Name,
            remainingQuantity = item.Quantity,
            item.QuantityUnit,
            item.Status,
            log.Reason,
            log.LoggedAt
        });
    }

    [HttpGet("boxes/{deviceCode}/consumption-history")]
    public async Task<IActionResult> GetConsumptionHistory(
        string deviceCode,
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
    {
        var userId = User.GetRequiredUserId();
        if (!await _db.UserOwnsBoxAsync(userId, deviceCode, ct))
            return NotFound(new { error = $"Box '{deviceCode}' not found." });

        var logs = await _db.ConsumptionHistories
            .AsNoTracking()
            .Where(c => c.Box!.DeviceCode == deviceCode)
            .OrderByDescending(c => c.ConsumedAt)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(c => new
            {
                c.Id,
                c.FoodItemId,
                c.FoodName,
                c.ConsumedQuantity,
                c.QuantityUnit,
                c.ConsumedAt
            })
            .ToListAsync(ct);

        return Ok(logs);
    }

    [HttpGet("boxes/{deviceCode}/waste-logs")]
    public async Task<IActionResult> GetWasteLogs(
        string deviceCode,
        [FromQuery] int limit = 50,
        CancellationToken ct = default)
    {
        var userId = User.GetRequiredUserId();
        if (!await _db.UserOwnsBoxAsync(userId, deviceCode, ct))
            return NotFound(new { error = $"Box '{deviceCode}' not found." });

        var logs = await _db.FoodWasteLogs
            .AsNoTracking()
            .Where(w => w.Box!.DeviceCode == deviceCode)
            .OrderByDescending(w => w.LoggedAt)
            .Take(Math.Clamp(limit, 1, 200))
            .Select(w => new
            {
                w.Id,
                w.FoodItemId,
                w.FoodName,
                w.WastedQuantity,
                w.QuantityUnit,
                w.Reason,
                w.LoggedAt
            })
            .ToListAsync(ct);

        return Ok(logs);
    }
}