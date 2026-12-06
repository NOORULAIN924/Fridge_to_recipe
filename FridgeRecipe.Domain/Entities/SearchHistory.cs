namespace FridgeRecipe.Domain.Entities;

public sealed class SearchHistory
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string EnteredIngredientsJson { get; set; } = "[]";
    public int? MatchedRecipeId { get; set; }
    public DateTimeOffset SearchedAt { get; set; }
}
