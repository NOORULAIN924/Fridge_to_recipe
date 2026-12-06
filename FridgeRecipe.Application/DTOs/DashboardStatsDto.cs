namespace FridgeRecipe.Application.DTOs;

public sealed record TopSearchedIngredientDto(string Ingredient, int SearchCount);
public sealed record PopularRecipeDto(int RecipeId, string Title, int SearchCount);
public sealed record WeeklySearchCountDto(DateOnly WeekStarting, int SearchCount);
public sealed record CommonIngredientPairDto(string FirstIngredient, string SecondIngredient, int SearchCount);

public sealed record DashboardStatsDto(
    int TotalSearches,
    IReadOnlyList<TopSearchedIngredientDto> TopSearchedIngredients,
    IReadOnlyList<PopularRecipeDto> PopularRecipes,
    IReadOnlyList<WeeklySearchCountDto> WeeklySearchCounts,
    IReadOnlyList<CommonIngredientPairDto> CommonIngredientPairs);
