namespace FridgeRecipe.Application.DTOs;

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
