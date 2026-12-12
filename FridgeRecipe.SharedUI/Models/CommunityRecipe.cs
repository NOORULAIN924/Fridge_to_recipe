namespace FridgeRecipe.SharedUI.Models;

public sealed record CommunityRecipe(
    Guid Id,
    string Title,
    string Description,
    IReadOnlyList<string> Ingredients,
    string Instructions,
    string Author,
    int Rating,
    DateTimeOffset SharedAt);
