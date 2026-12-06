using System.Text.Json;
using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Domain.Entities;
using FridgeRecipe.Domain.Services;

namespace FridgeRecipe.Application.UseCases;

public sealed class SearchRecipesUseCase(
    IRecipeRepository recipeRepository,
    IIngredientRepository ingredientRepository,
    IActivityRepository activityRepository,
    ICacheService cacheService,
    IRagRecipeService ragRecipeService,
    IngredientNormalizer normalizer,
    RecipeMatcher matcher,
    NutritionAndCostCalculator calculator)
{
    public async Task<IReadOnlyList<RecipeMatchDto>> ExecuteAsync(
        RecipeSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.UserId))
        {
            throw new ArgumentException("A user ID is required.", nameof(request));
        }

        if (request.MaxResults <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(request), "MaxResults must be greater than zero.");
        }

        var normalizedIngredients = request.Ingredients
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(normalizer.Normalize)
            .Distinct(StringComparer.Ordinal)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
        var cacheKey = $"recipe-search:{string.Join(",", normalizedIngredients)}:{request.MaxResults}";
        var cached = await cacheService.GetAsync<IReadOnlyList<RecipeMatchDto>>(cacheKey, cancellationToken);

        IReadOnlyList<RecipeMatchDto> results;
        if (cached is not null)
        {
            results = cached;
        }
        else
        {
            var generatedRecipes = await ragRecipeService.GenerateRecipesAsync(request, cancellationToken);
            var generatedInstructions = generatedRecipes
                .GroupBy(recipe => recipe.Id)
                .ToDictionary(group => group.Key, group => group.First().Instructions);
            var recipes = await recipeRepository.GetAllAsync(cancellationToken);
            var ingredientIds = recipes
                .SelectMany(recipe => recipe.RecipeIngredients)
                .Select(recipeIngredient => recipeIngredient.IngredientId)
                .Distinct()
                .ToArray();
            var ingredientEntities = await ingredientRepository.GetByIdsAsync(ingredientIds, cancellationToken);
            var ingredientsById = ingredientEntities.ToDictionary(ingredient => ingredient.Id);
            var resolvedIngredients = await ingredientRepository.GetByNormalizedNamesAsync(
                normalizedIngredients,
                cancellationToken);
            var availableNames = normalizedIngredients
                .Concat(resolvedIngredients.Select(ingredient => ingredient.NormalizedName))
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            var rankedMatches = matcher.Rank(recipes, ingredientsById, availableNames)
                .Take(request.MaxResults)
                .ToArray();

            results = rankedMatches.Select(match =>
            {
                var totals = calculator.Calculate(match.Recipe, ingredientsById);
                return new RecipeMatchDto(
                    match.Recipe.Id,
                    match.Recipe.Title,
                    match.Recipe.Description,
                    generatedInstructions.TryGetValue(match.Recipe.Id, out var instructions)
                        ? instructions
                        : match.Recipe.Instructions,
                    match.Recipe.PrepMinutes,
                    match.Recipe.Servings,
                    match.MatchPercentage,
                    match.MatchedIngredients,
                    match.MissingIngredients,
                    totals.EstimatedTotalCostPkr,
                    totals.EstimatedCostPerServingPkr,
                    totals.CaloriesPerServing,
                    totals.ProteinGramsPerServing,
                    totals.CarbsGramsPerServing,
                    totals.FatGramsPerServing,
                    totals.AllergyWarnings);
            }).ToArray();

            await cacheService.SetAsync(cacheKey, results, TimeSpan.FromMinutes(5), cancellationToken);
        }

        var searchHistory = new SearchHistory
        {
            UserId = request.UserId,
            EnteredIngredientsJson = JsonSerializer.Serialize(request.Ingredients),
            MatchedRecipeId = results.FirstOrDefault()?.RecipeId,
            SearchedAt = DateTimeOffset.UtcNow
        };
        await activityRepository.RecordSearchAsync(searchHistory, cancellationToken);
        return results;
    }
}
