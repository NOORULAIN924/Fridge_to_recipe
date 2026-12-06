using FridgeRecipe.Domain.Entities;

namespace FridgeRecipe.Domain.Services;

public sealed record RecipeMatch(
    Recipe Recipe,
    IReadOnlyList<string> MatchedIngredients,
    IReadOnlyList<string> MissingIngredients,
    decimal MatchPercentage);

public sealed class RecipeMatcher(IngredientNormalizer normalizer)
{
    public RecipeMatch Match(
        Recipe recipe,
        IReadOnlyDictionary<int, Ingredient> ingredients,
        IEnumerable<string> availableIngredients)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentNullException.ThrowIfNull(ingredients);
        ArgumentNullException.ThrowIfNull(availableIngredients);

        var available = availableIngredients
            .Select(normalizer.Normalize)
            .ToHashSet(StringComparer.Ordinal);

        var matched = new List<string>();
        var missing = new List<string>();
        foreach (var recipeIngredient in recipe.RecipeIngredients)
        {
            if (!ingredients.TryGetValue(recipeIngredient.IngredientId, out var ingredient))
            {
                throw new InvalidOperationException(
                    $"Ingredient {recipeIngredient.IngredientId} was not provided to the matcher.");
            }

            var name = normalizer.Normalize(ingredient.NormalizedName);
            if (available.Contains(name))
            {
                matched.Add(name);
            }
            else if (!recipeIngredient.IsOptional)
            {
                missing.Add(name);
            }
        }

        var requiredCount = matched.Count + missing.Count;
        var percentage = requiredCount == 0 ? 0 : decimal.Round(matched.Count * 100m / requiredCount, 2);
        return new RecipeMatch(recipe, matched, missing, percentage);
    }

    public IReadOnlyList<RecipeMatch> Rank(
        IEnumerable<Recipe> recipes,
        IReadOnlyDictionary<int, Ingredient> ingredients,
        IEnumerable<string> availableIngredients) =>
        recipes
            .Select(recipe => Match(recipe, ingredients, availableIngredients))
            .OrderByDescending(match => match.MatchPercentage)
            .ThenBy(match => match.MissingIngredients.Count)
            .ToArray();
}
