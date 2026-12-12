using FridgeRecipe.Api.Contracts;

namespace FridgeRecipe.Api.Services;

public interface IRecipeCatalogService
{
    /// <summary>Returns recipes matching the optional catalog filters.</summary>
    Task<IReadOnlyList<RecipeSummaryResponse>> GetRecipesAsync(
        string? title,
        string? ingredient,
        int? maxPrepMinutes,
        CancellationToken cancellationToken);

    /// <summary>Returns one recipe with ingredient details, or null when it does not exist.</summary>
    Task<RecipeDetailsResponse?> GetRecipeByIdAsync(int recipeId, CancellationToken cancellationToken);

    /// <summary>Returns the recipes saved by the specified user.</summary>
    Task<IReadOnlyList<RecipeSummaryResponse>> GetFavoritesAsync(
        string userId,
        CancellationToken cancellationToken);
}
