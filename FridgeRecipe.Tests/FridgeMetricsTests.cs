using FridgeRecipe.SharedUI.Models;
using FridgeRecipe.SharedUI.Services;

namespace FridgeRecipe.Tests;

public sealed class FridgeMetricsTests
{
    [Fact]
    public void ClassifyExpiry_marks_past_and_same_day_items_as_expired_or_today()
    {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(ExpiryStatus.ExpiredOrToday, FridgeMetrics.ClassifyExpiry(now.AddHours(-2), now));
        Assert.Equal(ExpiryStatus.ExpiredOrToday, FridgeMetrics.ClassifyExpiry(now.Date.AddHours(23), now));
    }

    [Fact]
    public void ClassifyExpiry_marks_the_next_48_hours_amber_and_later_items_fresh()
    {
        var now = new DateTimeOffset(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

        Assert.Equal(ExpiryStatus.ExpiringSoon, FridgeMetrics.ClassifyExpiry(now.AddHours(24), now));
        Assert.Equal(ExpiryStatus.ExpiringSoon, FridgeMetrics.ClassifyExpiry(now.AddHours(48), now));
        Assert.Equal(ExpiryStatus.Fresh, FridgeMetrics.ClassifyExpiry(now.AddHours(49), now));
    }

    [Fact]
    public void Summarize_counts_only_consumed_food_as_saved_money_and_prevented_waste()
    {
        var now = DateTimeOffset.UtcNow;
        var ingredients = new[]
        {
            new FridgeIngredient(Guid.NewGuid(), "Milk", "Dairy", 1, "kg", now.AddHours(20), 4, 1),
            new FridgeIngredient(Guid.NewGuid(), "Rice", "Grains", 2, "kg", now.AddDays(8), 3, 2)
        };
        var activities = new[]
        {
            new FridgeActivity(Guid.NewGuid(), FridgeActivityKind.Consumed, "Milk used", now, "Milk", 500, "g", 2),
            new FridgeActivity(Guid.NewGuid(), FridgeActivityKind.Consumed, "Rice used", now, "Rice", 1, "kg", 3),
            new FridgeActivity(Guid.NewGuid(), FridgeActivityKind.Wasted, "Bread wasted", now, "Bread", 400, "g", 5)
        };

        var summary = FridgeMetrics.Summarize(ingredients, activities, now);

        Assert.Equal(2, summary.ActiveItems);
        Assert.Equal(1, summary.ExpiringSoon);
        Assert.Equal(5m, summary.MoneySaved);
        Assert.Equal(1.5m, summary.WastePreventedKg);
    }
}
