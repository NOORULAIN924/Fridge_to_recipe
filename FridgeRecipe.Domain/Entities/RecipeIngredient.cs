namespace FridgeRecipe.Domain.Entities;

public sealed class RecipeIngredient
{
    public int RecipeId { get; set; }
    public int IngredientId { get; set; }
    public decimal QuantityInGrams { get; set; }
    public string DisplayUnit { get; set; } = string.Empty;
    public bool IsOptional { get; set; }
}
