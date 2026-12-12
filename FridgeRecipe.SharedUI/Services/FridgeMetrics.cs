using FridgeRecipe.SharedUI.Models;

namespace FridgeRecipe.SharedUI.Services;

public enum ExpiryStatus
{
    ExpiredOrToday,
    ExpiringSoon,
    Fresh
}

public static class FridgeMetrics
{
    public static ExpiryStatus ClassifyExpiry(DateTimeOffset expiresAt, DateTimeOffset now)
    {
        if (expiresAt.Date <= now.Date)
        {
            return ExpiryStatus.ExpiredOrToday;
        }

        return expiresAt <= now.AddHours(48)
            ? ExpiryStatus.ExpiringSoon
            : ExpiryStatus.Fresh;
    }

    public static FridgeSummary Summarize(
        IEnumerable<FridgeIngredient> ingredients,
        IEnumerable<FridgeActivity> activities,
        DateTimeOffset now)
    {
        var items = ingredients.ToArray();
        var activityItems = activities.ToArray();
        return new FridgeSummary(
            items.Length,
            items.Count(item => item.ExpiresAt > now && item.ExpiresAt <= now.AddHours(48)),
            CalculateMoneySaved(activityItems),
            CalculateWastePreventedKg(activityItems));
    }

    public static decimal CalculateMoneySaved(IEnumerable<FridgeActivity> activities) =>
        decimal.Round(
            activities
                .Where(activity => activity.Kind == FridgeActivityKind.Consumed)
                .Sum(activity => activity.EstimatedCost),
            2);

    public static decimal CalculateWastePreventedKg(IEnumerable<FridgeActivity> activities) =>
        decimal.Round(
            activities
                .Where(activity => activity.Kind == FridgeActivityKind.Consumed)
                .Sum(activity => ToKilograms(activity.Quantity, activity.Unit)),
            3);

    private static decimal ToKilograms(decimal quantity, string unit) =>
        unit.Trim().ToLowerInvariant() switch
        {
            "kg" or "kilogram" or "kilograms" => quantity,
            "g" or "gram" or "grams" => quantity / 1000m,
            _ => 0
        };
}
