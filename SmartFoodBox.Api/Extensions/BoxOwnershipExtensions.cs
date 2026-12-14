using Microsoft.EntityFrameworkCore;
using SmartFoodBox.Api.Data;
using SmartFoodBox.Api.Entities;

namespace SmartFoodBox.Api.Extensions;

public static class BoxOwnershipExtensions
{
    /// <summary>Restricts boxes to those owned by the given user.</summary>
    public static IQueryable<FoodBox> OwnedBy(this IQueryable<FoodBox> boxes, Guid userId) =>
        boxes.Where(b => b.UserId == userId);

    public static Task<bool> UserOwnsBoxAsync(this AppDbContext db, Guid userId, string deviceCode, CancellationToken ct) =>
        db.FoodBoxes.AnyAsync(b => b.UserId == userId && b.DeviceCode == deviceCode, ct);
}
