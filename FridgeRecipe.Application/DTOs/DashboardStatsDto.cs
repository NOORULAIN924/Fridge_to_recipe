namespace FridgeRecipe.Application.DTOs;

/// <summary>A frequently searched ingredient and its search count.</summary>
public sealed record TopSearchedIngredientDto(string Ingredient, int SearchCount);
/// <summary>A frequently matched recipe and its search count.</summary>
public sealed record PopularRecipeDto(int RecipeId, string Title, int SearchCount);
/// <summary>The number of searches beginning in a given week.</summary>
public sealed record WeeklySearchCountDto(DateOnly WeekStarting, int SearchCount);
/// <summary>A commonly searched ingredient pair and its count.</summary>
public sealed record CommonIngredientPairDto(string FirstIngredient, string SecondIngredient, int SearchCount);
/// <summary>Values used to populate dashboard summary cards.</summary>
public sealed record DashboardSummaryCardsDto(
    int TotalSearches,
    int TotalFavorites,
    int AvailableRecipes,
    int SearchesThisWeek);

/// <summary>Aggregate search activity and recipe popularity for the dashboard.</summary>
public sealed record DashboardStatsDto(
    int TotalSearches,
    DashboardSummaryCardsDto SummaryCards,
    IReadOnlyList<TopSearchedIngredientDto> TopSearchedIngredients,
    IReadOnlyList<PopularRecipeDto> PopularRecipes,
    IReadOnlyList<WeeklySearchCountDto> WeeklySearchCounts,
    IReadOnlyList<CommonIngredientPairDto> CommonIngredientPairs);
