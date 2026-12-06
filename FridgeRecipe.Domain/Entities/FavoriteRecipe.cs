namespace FridgeRecipe.Domain.Entities;

public sealed class FavoriteRecipe
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int RecipeId { get; set; }
    public DateTimeOffset SavedAt { get; set; }
}
