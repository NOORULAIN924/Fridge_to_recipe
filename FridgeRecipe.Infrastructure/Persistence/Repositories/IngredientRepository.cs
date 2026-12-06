using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FridgeRecipe.Infrastructure.Persistence.Repositories;

public sealed class IngredientRepository(AppDbContext dbContext, ICacheService cacheService)
    : IIngredientRepository
{
    public async Task<IReadOnlyList<Ingredient>> GetByIdsAsync(
        IReadOnlyCollection<int> ingredientIds,
        CancellationToken cancellationToken = default)
    {
        var orderedIds = ingredientIds.Distinct().Order().ToArray();
        var key = $"ingredients:ids:{string.Join(",", orderedIds)}";
        var cached = await cacheService.GetAsync<IReadOnlyList<Ingredient>>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var ingredients = await dbContext.Ingredients
            .AsNoTracking()
            .Where(ingredient => orderedIds.Contains(ingredient.Id))
            .OrderBy(ingredient => ingredient.Id)
            .ToArrayAsync(cancellationToken);
        await cacheService.SetAsync(key, ingredients, cancellationToken: cancellationToken);
        return ingredients;
    }

    public async Task<IReadOnlyList<Ingredient>> GetByNormalizedNamesAsync(
        IReadOnlyCollection<string> normalizedNames,
        CancellationToken cancellationToken = default)
    {
        var names = normalizedNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();
        var key = $"ingredients:names:{string.Join(",", names)}";
        var cached = await cacheService.GetAsync<IReadOnlyList<Ingredient>>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var ingredients = await dbContext.Ingredients
            .AsNoTracking()
            .Where(ingredient => names.Contains(ingredient.NormalizedName))
            .OrderBy(ingredient => ingredient.NormalizedName)
            .ToArrayAsync(cancellationToken);
        await cacheService.SetAsync(key, ingredients, cancellationToken: cancellationToken);
        return ingredients;
    }
}
