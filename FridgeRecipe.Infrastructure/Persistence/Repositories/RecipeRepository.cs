using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FridgeRecipe.Infrastructure.Persistence.Repositories;

public sealed class RecipeRepository(AppDbContext dbContext, ICacheService cacheService) : IRecipeRepository
{
    private const string AllRecipesCacheKey = "recipes:all";

    public async Task<IReadOnlyList<Recipe>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var cached = await cacheService.GetAsync<IReadOnlyList<Recipe>>(AllRecipesCacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var recipes = await dbContext.Recipes
            .AsNoTracking()
            .Include(recipe => recipe.RecipeIngredients)
            .OrderBy(recipe => recipe.Id)
            .ToArrayAsync(cancellationToken);
        await cacheService.SetAsync(AllRecipesCacheKey, recipes, cancellationToken: cancellationToken);
        return recipes;
    }

    public async Task<Recipe?> GetByIdAsync(int recipeId, CancellationToken cancellationToken = default)
    {
        var key = $"recipes:id:{recipeId}";
        var cached = await cacheService.GetAsync<Recipe>(key, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var recipe = await dbContext.Recipes
            .AsNoTracking()
            .Include(item => item.RecipeIngredients)
            .SingleOrDefaultAsync(item => item.Id == recipeId, cancellationToken);
        if (recipe is not null)
        {
            await cacheService.SetAsync(key, recipe, cancellationToken: cancellationToken);
        }

        return recipe;
    }

    public async Task AddAsync(Recipe recipe, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        dbContext.Recipes.Add(recipe);
        await dbContext.SaveChangesAsync(cancellationToken);
        await cacheService.RemoveByPrefixAsync("recipes:", cancellationToken);
        await cacheService.RemoveByPrefixAsync("recipe-search:", cancellationToken);
    }
}
