namespace FridgeRecipe.Application.DTOs;

public sealed record DetectedIngredientDto(
    string Name,
    string Category,
    decimal EstimatedQuantity,
    string Unit,
    int SuggestedExpiryDays,
    double Confidence);
