using FridgeRecipe.Domain.Entities;

namespace FridgeRecipe.Application.Interfaces;

public interface IIngredientRepository
{
    Task<IReadOnlyList<Ingredient>> GetByIdsAsync(
        IReadOnlyCollection<int> ingredientIds,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Ingredient>> GetByNormalizedNamesAsync(
        IReadOnlyCollection<string> normalizedNames,
        CancellationToken cancellationToken = default);
}
