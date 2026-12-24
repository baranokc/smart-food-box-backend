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
public class FoodItemsController : ControllerBase
{
    private static readonly string[] ValidStatuses = ["Fresh", "Risk", "Consumed", "Spoiled"];
    private readonly AppDbContext _db;

    public FoodItemsController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(CancellationToken ct)
    {
        var categories = await _db.FoodCategories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .Select(c => new { c.Id, c.Name, c.Description })
            .ToListAsync(ct);

        return Ok(categories);
    }

    [HttpGet("boxes/{deviceCode}/items")]
    public async Task<IActionResult> GetBoxItems(string deviceCode, CancellationToken ct)
    {
        var userId = User.GetRequiredUserId();
        if (!await _db.UserOwnsBoxAsync(userId, deviceCode, ct))
            return NotFound(new { error = $"Box '{deviceCode}' not found." });

        var now = DateTime.UtcNow;

        var rawItems = await _db.FoodItems
            .AsNoTracking()
            .Where(i => i.Box!.DeviceCode == deviceCode)
            .OrderBy(i => i.ExpectedExpirationAt)
            .Select(i => new
            {
                i.Id,
                i.Name,
                Category = i.Category!.Name,
                i.Quantity,
                i.QuantityUnit,
                i.StoredAt,
                i.ExpectedExpirationAt,
                i.Status,
                i.AccumulatedShelfLifeLossHours,
                i.Notes
            })
            .ToListAsync(ct);

        var items = rawItems.Select(i =>
        {
            var (freshnessStatus, remainingDays) = FoodFreshness.Evaluate(
                i.Status, i.ExpectedExpirationAt, i.AccumulatedShelfLifeLossHours, now);

            return new
            {
                i.Id,
                i.Name,
                i.Category,
                i.Quantity,
                i.QuantityUnit,
                i.StoredAt,
                i.ExpectedExpirationAt,
                i.Status,
                FreshnessStatus = freshnessStatus,
                EstimatedRemainingDays = remainingDays,
                i.Notes
            };
        });

        return Ok(items);
    }

    [HttpPost("boxes/{deviceCode}/items")]
    public async Task<IActionResult> AddFoodItem(
        string deviceCode,
        [FromBody] CreateFoodItemDto dto,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { error = "Name is required." });

        if (dto.Quantity <= 0)
            return BadRequest(new { error = "Quantity must be greater than 0." });

        var userId = User.GetRequiredUserId();
        var box = await _db.FoodBoxes.OwnedBy(userId).FirstOrDefaultAsync(b => b.DeviceCode == deviceCode, ct);
        if (box is null) return NotFound(new { error = $"Box '{deviceCode}' not found." });

        if (!await _db.FoodCategories.AnyAsync(c => c.Id == dto.CategoryId && c.IsActive, ct))
            return BadRequest(new { error = "CategoryId is not a known food category." });

        var expirationUtc = DateTime.SpecifyKind(dto.ExpectedExpirationAt, DateTimeKind.Utc);
        var now = DateTime.UtcNow;
        var (freshnessStatus, remainingDays) = FoodFreshness.Evaluate("Fresh", expirationUtc, 0, now);

        var item = new FoodItem
        {
            Id = Guid.NewGuid(),
            BoxId = box.Id,
            CategoryId = dto.CategoryId,
            Name = dto.Name,
            Quantity = dto.Quantity,
            QuantityUnit = dto.QuantityUnit,
            StoredAt = now,
            ExpectedExpirationAt = expirationUtc,
            Status = "Fresh",
            Notes = dto.Notes
        };

        _db.FoodItems.Add(item);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(
            nameof(GetBoxItems),
            new { deviceCode },
            new
            {
                item.Id,
                item.Name,
                item.Status,
                FreshnessStatus = freshnessStatus,
                EstimatedRemainingDays = remainingDays
            });
    }

    [HttpPatch("items/{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        [FromBody] UpdateFoodItemStatusDto dto,
        CancellationToken ct)
    {
        // "Expired" is accepted from clients and stored as "Spoiled"
        var requested = dto.Status == "Expired" ? "Spoiled" : dto.Status;
        if (!ValidStatuses.Contains(requested))
            return BadRequest(new { error = $"Status must be one of: {string.Join(", ", ValidStatuses)}" });

        var userId = User.GetRequiredUserId();
        var item = await _db.FoodItems.FirstOrDefaultAsync(i => i.Id == id && i.Box!.UserId == userId, ct);
        if (item is null) return NotFound();

        item.Status = requested;
        await _db.SaveChangesAsync(ct);

        return Ok(new { item.Id, item.Status });
    }
}