using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Domain.Entities;

namespace FridgeRecipe.Application.Interfaces;

public interface IRagRecipeService
{
    Task<IReadOnlyList<Recipe>> GenerateRecipesAsync(
        RecipeSearchRequest request,
        CancellationToken cancellationToken = default);
}
