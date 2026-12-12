using System.Text.Json;
using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Domain.Entities;
using FridgeRecipe.Infrastructure.Realtime;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace FridgeRecipe.Infrastructure.Persistence.Repositories;

public sealed class ActivityRepository(
    AppDbContext dbContext,
    IBackgroundTaskQueue taskQueue,
    ICacheService cacheService,
    ILogger<ActivityRepository> logger) : IActivityRepository
{
    public async Task RecordSearchAsync(
        SearchHistory searchHistory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(searchHistory);
        await taskQueue.QueueAsync(async (services, token) =>
        {
            var context = services.GetRequiredService<AppDbContext>();
            context.SearchHistories.Add(searchHistory);
            await context.SaveChangesAsync(token);
            await cacheService.RemoveAsync("dashboard-stats", token);

            var stats = await services.GetRequiredService<IActivityRepository>()
                .GetDashboardStatsAsync(token);
            await services.GetRequiredService<IDashboardNotifier>()
                .NotifyDashboardUpdatedAsync(searchHistory.UserId, stats, token);
            logger.LogDebug("Recorded a search and notified the user's dashboard.");
        }, cancellationToken);
    }

    public Task<FavoriteRecipe?> GetFavoriteAsync(
        string userId,
        int recipeId,
        CancellationToken cancellationToken = default) =>
        dbContext.FavoriteRecipes
            .AsNoTracking()
            .SingleOrDefaultAsync(
                favorite => favorite.UserId == userId && favorite.RecipeId == recipeId,
                cancellationToken);

    public async Task<IReadOnlyList<FavoriteRecipe>> GetFavoritesAsync(
        string userId,
        CancellationToken cancellationToken = default) =>
        await dbContext.FavoriteRecipes
            .AsNoTracking()
            .Where(favorite => favorite.UserId == userId)
            .OrderByDescending(favorite => favorite.SavedAt)
            .ToArrayAsync(cancellationToken);

    public async Task AddFavoriteAsync(
        FavoriteRecipe favorite,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(favorite);
        dbContext.FavoriteRecipes.Add(favorite);
        await dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateDashboardAsync(cancellationToken);
    }

    public async Task RemoveFavoriteAsync(
        FavoriteRecipe favorite,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(favorite);
        dbContext.FavoriteRecipes.Remove(favorite);
        await dbContext.SaveChangesAsync(cancellationToken);
        await InvalidateDashboardAsync(cancellationToken);
    }

    public async Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default)
    {
        var histories = await dbContext.SearchHistories
            .AsNoTracking()
            .OrderByDescending(history => history.SearchedAt)
            .ToArrayAsync(cancellationToken);
        var ingredientSearches = histories
            .Select(history => (History: history, Ingredients: ReadIngredients(history)))
            .ToArray();

        var topIngredients = ingredientSearches
            .SelectMany(item => item.Ingredients)
            .GroupBy(ingredient => ingredient, StringComparer.Ordinal)
            .Select(group => new TopSearchedIngredientDto(group.Key, group.Count()))
            .OrderByDescending(item => item.SearchCount)
            .ThenBy(item => item.Ingredient, StringComparer.Ordinal)
            .Take(10)
            .ToArray();

        var popularRecipeCounts = histories
            .Where(history => history.MatchedRecipeId.HasValue)
            .GroupBy(history => history.MatchedRecipeId!.Value)
            .Select(group => new { RecipeId = group.Key, SearchCount = group.Count() })
            .OrderByDescending(item => item.SearchCount)
            .Take(10)
            .ToArray();
        var popularRecipeIds = popularRecipeCounts.Select(item => item.RecipeId).ToArray();
        var recipeTitles = await dbContext.Recipes
            .AsNoTracking()
            .Where(recipe => popularRecipeIds.Contains(recipe.Id))
            .ToDictionaryAsync(recipe => recipe.Id, recipe => recipe.Title, cancellationToken);
        var popularRecipes = popularRecipeCounts
            .Where(item => recipeTitles.ContainsKey(item.RecipeId))
            .Select(item => new PopularRecipeDto(
                item.RecipeId,
                recipeTitles[item.RecipeId],
                item.SearchCount))
            .ToArray();

        var currentDate = DateOnly.FromDateTime(DateTime.UtcNow);
        var currentWeek = GetMonday(currentDate);
        var firstWeek = currentWeek.AddDays(-7 * 11);
        var weeklySearchCounts = Enumerable.Range(0, 12)
            .Select(offset =>
            {
                var weekStarting = firstWeek.AddDays(offset * 7);
                var nextWeek = weekStarting.AddDays(7);
                var count = histories.Count(history =>
                {
                    var searchedOn = DateOnly.FromDateTime(history.SearchedAt.UtcDateTime);
                    return searchedOn >= weekStarting && searchedOn < nextWeek;
                });
                return new WeeklySearchCountDto(weekStarting, count);
            })
            .ToArray();
        var searchesThisWeek = histories.Count(history =>
        {
            var searchedOn = DateOnly.FromDateTime(history.SearchedAt.UtcDateTime);
            return searchedOn >= currentWeek && searchedOn < currentWeek.AddDays(7);
        });
        var totalFavorites = await dbContext.FavoriteRecipes.CountAsync(cancellationToken);
        var availableRecipes = await dbContext.Recipes.CountAsync(cancellationToken);

        var commonPairs = ingredientSearches
            .SelectMany(item => GetPairs(item.Ingredients))
            .GroupBy(pair => pair, StringComparer.Ordinal)
            .Select(group =>
            {
                var ingredients = group.Key.Split('\0');
                return new CommonIngredientPairDto(ingredients[0], ingredients[1], group.Count());
            })
            .OrderByDescending(pair => pair.SearchCount)
            .ThenBy(pair => pair.FirstIngredient, StringComparer.Ordinal)
            .ThenBy(pair => pair.SecondIngredient, StringComparer.Ordinal)
            .Take(10)
            .ToArray();

        return new DashboardStatsDto(
            histories.Length,
            new DashboardSummaryCardsDto(
                histories.Length,
                totalFavorites,
                availableRecipes,
                searchesThisWeek),
            topIngredients,
            popularRecipes,
            weeklySearchCounts,
            commonPairs);
    }

    private async Task InvalidateDashboardAsync(CancellationToken cancellationToken) =>
        await cacheService.RemoveAsync("dashboard-stats", cancellationToken);

    private IReadOnlyList<string> ReadIngredients(SearchHistory history)
    {
        try
        {
            return (JsonSerializer.Deserialize<string[]>(history.EnteredIngredientsJson) ?? [])
                .Where(ingredient => !string.IsNullOrWhiteSpace(ingredient))
                .Select(ingredient => ingredient.Trim().ToLowerInvariant())
                .Distinct(StringComparer.Ordinal)
                .ToArray();
        }
        catch (JsonException exception)
        {
            logger.LogWarning(exception, "Ignoring malformed ingredients JSON for search {SearchId}.", history.Id);
            return [];
        }
    }

    private static IEnumerable<string> GetPairs(IReadOnlyList<string> ingredients)
    {
        for (var first = 0; first < ingredients.Count; first++)
        {
            for (var second = first + 1; second < ingredients.Count; second++)
            {
                var pair = new[] { ingredients[first], ingredients[second] };
                Array.Sort(pair, StringComparer.Ordinal);
                yield return string.Join('\0', pair);
            }
        }
    }

    private static DateOnly GetMonday(DateOnly date) =>
        date.AddDays(-(((int)date.DayOfWeek + 6) % 7));
}
