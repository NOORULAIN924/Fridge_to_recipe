using FridgeRecipe.Api.Contracts;
using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Domain.Entities;
using FridgeRecipe.Domain.Services;

namespace FridgeRecipe.Api.Services;

public sealed class RecipeCatalogService(
    IRecipeRepository recipeRepository,
    IIngredientRepository ingredientRepository,
    IActivityRepository activityRepository,
    IngredientNormalizer normalizer) : IRecipeCatalogService
{
    public async Task<IReadOnlyList<RecipeSummaryResponse>> GetRecipesAsync(
        string? title,
        string? ingredient,
        int? maxPrepMinutes,
        CancellationToken cancellationToken)
    {
        var recipes = await recipeRepository.GetAllAsync(cancellationToken);
        var ingredients = await GetIngredientMapAsync(recipes, cancellationToken);
        var normalizedFilter = string.IsNullOrWhiteSpace(ingredient)
            ? null
            : normalizer.Normalize(ingredient);

        return recipes
            .Where(recipe => string.IsNullOrWhiteSpace(title)
                || recipe.Title.Contains(title, StringComparison.OrdinalIgnoreCase))
            .Where(recipe => !maxPrepMinutes.HasValue || recipe.PrepMinutes <= maxPrepMinutes.Value)
            .Where(recipe => normalizedFilter is null || recipe.RecipeIngredients.Any(item =>
                ingredients.TryGetValue(item.IngredientId, out var itemIngredient)
                && itemIngredient.NormalizedName.Contains(normalizedFilter, StringComparison.Ordinal)))
            .Select(recipe => ToSummary(recipe, ingredients))
            .ToArray();
    }

    public async Task<RecipeDetailsResponse?> GetRecipeByIdAsync(
        int recipeId,
        CancellationToken cancellationToken)
    {
        var recipe = await recipeRepository.GetByIdAsync(recipeId, cancellationToken);
        if (recipe is null)
        {
            return null;
        }

        var ingredients = await GetIngredientMapAsync([recipe], cancellationToken);
        return new RecipeDetailsResponse(
            recipe.Id,
            recipe.Title,
            recipe.Description,
            recipe.Instructions,
            recipe.PrepMinutes,
            recipe.Servings,
            recipe.RecipeIngredients
                .Where(item => ingredients.ContainsKey(item.IngredientId))
                .Select(item => new RecipeIngredientResponse(
                    item.IngredientId,
                    ingredients[item.IngredientId].Name,
                    item.QuantityInGrams,
                    item.DisplayUnit,
                    item.IsOptional))
                .ToArray());
    }

    public async Task<IReadOnlyList<RecipeSummaryResponse>> GetFavoritesAsync(
        string userId,
        CancellationToken cancellationToken)
    {
        var favoriteIds = (await activityRepository.GetFavoritesAsync(userId, cancellationToken))
            .Select(favorite => favorite.RecipeId)
            .ToHashSet();
        if (favoriteIds.Count == 0)
        {
            return [];
        }

        var recipes = (await recipeRepository.GetAllAsync(cancellationToken))
            .Where(recipe => favoriteIds.Contains(recipe.Id))
            .ToArray();
        var ingredients = await GetIngredientMapAsync(recipes, cancellationToken);
        return recipes.Select(recipe => ToSummary(recipe, ingredients)).ToArray();
    }

    private async Task<IReadOnlyDictionary<int, Ingredient>> GetIngredientMapAsync(
        IReadOnlyList<Recipe> recipes,
        CancellationToken cancellationToken)
    {
        var ingredientIds = recipes
            .SelectMany(recipe => recipe.RecipeIngredients)
            .Select(item => item.IngredientId)
            .Distinct()
            .ToArray();
        var ingredients = await ingredientRepository.GetByIdsAsync(ingredientIds, cancellationToken);
        return ingredients.ToDictionary(ingredient => ingredient.Id);
    }

    private static RecipeSummaryResponse ToSummary(
        Recipe recipe,
        IReadOnlyDictionary<int, Ingredient> ingredients) =>
        new(
            recipe.Id,
            recipe.Title,
            recipe.Description,
            recipe.PrepMinutes,
            recipe.Servings,
            recipe.RecipeIngredients
                .Where(item => ingredients.ContainsKey(item.IngredientId))
                .Select(item => ingredients[item.IngredientId].Name)
                .Distinct(StringComparer.Ordinal)
                .ToArray());
}
