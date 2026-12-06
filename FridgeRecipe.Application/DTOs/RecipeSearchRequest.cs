namespace FridgeRecipe.Application.DTOs;

public sealed record RecipeSearchRequest(
    string UserId,
    IReadOnlyList<string> Ingredients,
    int MaxResults = 20);
