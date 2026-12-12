namespace FridgeRecipe.SharedUI.Models;

public sealed record FridgeIngredient(
    Guid Id,
    string Name,
    string Category,
    decimal Quantity,
    string Unit,
    DateTimeOffset ExpiresAt,
    decimal EstimatedCost,
    decimal OriginalQuantity);
