namespace SmartFoodBox.Api.Services;

/// <summary>
/// Freshness shown to clients. Combines the spoilage engine's stored status with the time left right
/// now, because the stored status only changes when the box sends telemetry.
/// </summary>
public static class FoodFreshness
{
    private const int RiskWithinDays = 2;

    public static (string Status, int RemainingDays) Evaluate(
        string storedStatus, DateTime expectedExpirationAt, double shelfLifeLossHours, DateTime now)
    {
        var expiresAt = expectedExpirationAt.AddHours(-shelfLifeLossHours);
        var remainingDays = (expiresAt.Date - now.Date).Days;

        var status = storedStatus == "Consumed" ? "Consumed"
            : storedStatus == "Spoiled" || expiresAt <= now ? "Spoiled"
            : storedStatus == "Risk" || remainingDays <= RiskWithinDays ? "Risk"
            : "Fresh";

        return (status, remainingDays);
    }
}
