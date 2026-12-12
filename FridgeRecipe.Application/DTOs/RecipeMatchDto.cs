namespace FridgeRecipe.Application.DTOs;

/// <summary>A recipe result ranked against the ingredients supplied in a search.</summary>
public sealed record RecipeMatchDto(
    int RecipeId,
    string Title,
    string Description,
    string Instructions,
    int PrepMinutes,
    int Servings,
    decimal MatchPercentage,
    IReadOnlyList<string> MatchedIngredients,
    IReadOnlyList<string> MissingIngredients,
    decimal EstimatedTotalCostPkr,
    decimal EstimatedCostPerServingPkr,
    decimal CaloriesPerServing,
    decimal ProteinGramsPerServing,
    decimal CarbsGramsPerServing,
    decimal FatGramsPerServing,
    IReadOnlyList<string> AllergyWarnings);
