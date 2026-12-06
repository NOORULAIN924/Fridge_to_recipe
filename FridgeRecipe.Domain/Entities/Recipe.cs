namespace FridgeRecipe.Domain.Entities;

public sealed class Recipe
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Instructions { get; set; } = string.Empty;
    public int PrepMinutes { get; set; }
    public int Servings { get; set; }
    public float[]? Embedding { get; set; }
    public List<RecipeIngredient> RecipeIngredients { get; set; } = [];
}
