using FridgeRecipe.Application.DTOs;

namespace FridgeRecipe.SharedUI.Services;

public static class RecipePriorityScorer
{
    public static decimal Score(RecipeMatchDto match, IEnumerable<string> expiringIngredients)
    {
        ArgumentNullException.ThrowIfNull(match);
        ArgumentNullException.ThrowIfNull(expiringIngredients);

        var expiring = expiringIngredients
            .Select(Normalize)
            .ToHashSet(StringComparer.Ordinal);
        var rescuedCount = match.MatchedIngredients
            .Select(Normalize)
            .Distinct(StringComparer.Ordinal)
            .Count(expiring.Contains);
        return Math.Min(100m, match.MatchPercentage + rescuedCount * 8m);
    }

    private static string Normalize(string ingredient) =>
        ingredient.Trim().ToLowerInvariant();
}
