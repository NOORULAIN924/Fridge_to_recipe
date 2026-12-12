namespace FridgeRecipe.SharedUI.Models;

public enum FridgeActivityKind
{
    Added,
    Consumed,
    Wasted,
    Deleted,
    RecipeCooked
}

public sealed record FridgeActivity(
    Guid Id,
    FridgeActivityKind Kind,
    string Message,
    DateTimeOffset OccurredAt,
    string? ItemName = null,
    decimal Quantity = 0,
    string Unit = "g",
    decimal EstimatedCost = 0);

public sealed record FridgeSummary(
    int ActiveItems,
    int ExpiringSoon,
    decimal MoneySaved,
    decimal WastePreventedKg);
