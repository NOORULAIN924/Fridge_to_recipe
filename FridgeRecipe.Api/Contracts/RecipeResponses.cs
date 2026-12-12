namespace FridgeRecipe.Api.Contracts;

/// <summary>A recipe summary for recipe and favorite lists.</summary>
public sealed record RecipeSummaryResponse(
    int Id,
    string Title,
    string Description,
    int PrepMinutes,
    int Servings,
    IReadOnlyList<string> Ingredients);

/// <summary>A recipe ingredient with its amount and optional status.</summary>
public sealed record RecipeIngredientResponse(
    int IngredientId,
    string Name,
    decimal QuantityInGrams,
    string DisplayUnit,
    bool IsOptional);

/// <summary>Full recipe details, including instructions and ingredient amounts.</summary>
public sealed record RecipeDetailsResponse(
    int Id,
    string Title,
    string Description,
    string Instructions,
    int PrepMinutes,
    int Servings,
    IReadOnlyList<RecipeIngredientResponse> Ingredients);

/// <summary>Confirms that a recipe is saved to the authenticated user's favorites.</summary>
public sealed record FavoriteSavedResponse(int RecipeId, bool IsFavorite);
