using System.Net.Http;
using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Domain.Entities;
using FridgeRecipe.Domain.Services;
using FridgeRecipe.Infrastructure.Persistence;
using Google;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.Google;
using Pgvector;

namespace FridgeRecipe.Infrastructure.AI;

public sealed class SemanticKernelRagService : IRagRecipeService
{
    private const int EmbeddingDimensions = 768;
    private readonly AppDbContext _dbContext;
    private readonly IRecipeRepository _recipeRepository;
    private readonly IIngredientRepository _ingredientRepository;
    private readonly IngredientNormalizer _normalizer;
    private readonly RecipeMatcher _matcher;
    private readonly ILogger<SemanticKernelRagService> _logger;
    private readonly string? _apiKey;
    private readonly Kernel? _kernel;

    public SemanticKernelRagService(
        IConfiguration configuration,
        AppDbContext dbContext,
        IRecipeRepository recipeRepository,
        IIngredientRepository ingredientRepository,
        IngredientNormalizer normalizer,
        RecipeMatcher matcher,
        ILogger<SemanticKernelRagService> logger)
    {
        _dbContext = dbContext;
        _recipeRepository = recipeRepository;
        _ingredientRepository = ingredientRepository;
        _normalizer = normalizer;
        _matcher = matcher;
        _logger = logger;
        _apiKey = configuration["Gemini:ApiKey"];

        if (!string.IsNullOrWhiteSpace(_apiKey))
        {
            var builder = Kernel.CreateBuilder();
            builder.AddGoogleAIGeminiChatCompletion("gemini-2.5-flash", _apiKey);
            builder.AddGoogleAIEmbeddingGenerator(
                "gemini-embedding-001",
                _apiKey,
                dimensions: EmbeddingDimensions);
            _kernel = builder.Build();
        }
    }

    public async Task<IReadOnlyList<Recipe>> GenerateRecipesAsync(
        RecipeSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var availableNames = request.Ingredients
            .Where(ingredient => !string.IsNullOrWhiteSpace(ingredient))
            .Select(_normalizer.Normalize)
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        var allRecipes = await _recipeRepository.GetAllAsync(cancellationToken);
        if (allRecipes.Count == 0)
        {
            return [];
        }

        var ingredientIds = allRecipes
            .SelectMany(recipe => recipe.RecipeIngredients)
            .Select(item => item.IngredientId)
            .Distinct()
            .ToArray();
        var ingredients = await _ingredientRepository.GetByIdsAsync(ingredientIds, cancellationToken);
        var ingredientMap = ingredients.ToDictionary(ingredient => ingredient.Id);
        var ranked = _matcher.Rank(allRecipes, ingredientMap, availableNames)
            .Take(Math.Clamp(request.MaxResults, 1, 20))
            .ToArray();
        if (_kernel is null || string.IsNullOrWhiteSpace(_apiKey))
        {
            return ranked.Select(match => match.Recipe).ToArray();
        }

        try
        {
            var embeddingGenerator = _kernel.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>();
            var queryText = $"Pakistani home recipes using leftover ingredients: {string.Join(", ", availableNames)}";
            var embeddings = await embeddingGenerator.GenerateAsync(
                [queryText],
                cancellationToken: cancellationToken);
            if (embeddings.Count != 1 || embeddings[0].Vector.Length != EmbeddingDimensions)
            {
                throw new InvalidOperationException(
                    $"Gemini returned an invalid query embedding; expected one {EmbeddingDimensions}-dimension vector.");
            }

            var queryVector = embeddings[0].Vector.ToArray();
            var candidateIds = ranked.Select(match => match.Recipe.Id).ToArray();
            await GenerateMissingRecipeEmbeddingsAsync(
                candidateIds,
                ingredientMap,
                embeddingGenerator,
                cancellationToken);
            var semanticallyRanked = await RetrieveByVectorAsync(
                candidateIds,
                queryVector,
                cancellationToken);
            var retrievedRecipes = semanticallyRanked.Count > 0
                ? semanticallyRanked
                : ranked.Select(match => match.Recipe).ToArray();

            var chatService = _kernel.GetRequiredService<IChatCompletionService>();
            var output = new List<Recipe>(retrievedRecipes.Count);
            foreach (var recipe in retrievedRecipes)
            {
                var optionalMissing = recipe.RecipeIngredients
                    .Where(item => item.IsOptional
                        && ingredientMap.TryGetValue(item.IngredientId, out var ingredient)
                        && !availableNames.Contains(_normalizer.Normalize(ingredient.NormalizedName), StringComparer.Ordinal))
                    .Select(item => ingredientMap[item.IngredientId].Name)
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();
                var prompt = BuildPrompt(recipe, ingredients, availableNames, optionalMissing);
                var history = new ChatHistory();
                history.AddUserMessage(prompt);
                var responses = await chatService.GetChatMessageContentsAsync(
                    history,
                    cancellationToken: cancellationToken);
                var instructions = responses.FirstOrDefault()?.Content;

                if (string.IsNullOrWhiteSpace(instructions))
                {
                    instructions = recipe.Instructions;
                }

                if (optionalMissing.Length > 0)
                {
                    instructions = $"Optional ingredients not provided: {string.Join(", ", optionalMissing)}.\n\n{instructions}";
                }

                output.Add(new Recipe
                {
                    Id = recipe.Id,
                    Title = recipe.Title,
                    Description = recipe.Description,
                    Instructions = instructions,
                    PrepMinutes = recipe.PrepMinutes,
                    Servings = recipe.Servings,
                    Embedding = recipe.Embedding,
                    RecipeIngredients = recipe.RecipeIngredients
                });
            }

            return output;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "Gemini is unavailable; returning stored recipe instructions.");
            return ranked.Select(match => match.Recipe).ToArray();
        }
        catch (GoogleApiException exception)
        {
            _logger.LogWarning(exception, "Gemini request failed; returning stored recipe instructions.");
            return ranked.Select(match => match.Recipe).ToArray();
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "Gemini request timed out; returning stored recipe instructions.");
            return ranked.Select(match => match.Recipe).ToArray();
        }
    }

    private async Task<IReadOnlyList<Recipe>> RetrieveByVectorAsync(
        int[] candidateIds,
        float[] queryEmbedding,
        CancellationToken cancellationToken)
    {
        if (candidateIds.Length == 0)
        {
            return [];
        }

        var vector = new Vector(queryEmbedding);
        return await _dbContext.Recipes
            .FromSqlInterpolated($"""
                SELECT * FROM recipes
                WHERE "Id" = ANY({candidateIds}) AND "Embedding" IS NOT NULL
                ORDER BY "Embedding" <=> {vector}
                LIMIT 8
                """)
            .AsNoTracking()
            .Include(recipe => recipe.RecipeIngredients)
            .ToArrayAsync(cancellationToken);
    }

    private async Task GenerateMissingRecipeEmbeddingsAsync(
        int[] candidateIds,
        IReadOnlyDictionary<int, Ingredient> ingredients,
        IEmbeddingGenerator<string, Embedding<float>> embeddingGenerator,
        CancellationToken cancellationToken)
    {
        var recipesWithoutEmbeddings = await _dbContext.Recipes
            .Where(recipe => candidateIds.Contains(recipe.Id) && recipe.Embedding == null)
            .Include(recipe => recipe.RecipeIngredients)
            .ToArrayAsync(cancellationToken);
        if (recipesWithoutEmbeddings.Length == 0)
        {
            return;
        }

        var texts = recipesWithoutEmbeddings.Select(recipe =>
        {
            var names = recipe.RecipeIngredients
                .Where(item => ingredients.ContainsKey(item.IngredientId))
                .Select(item => ingredients[item.IngredientId].Name);
            return $"{recipe.Title}. {recipe.Description}. Ingredients: {string.Join(", ", names)}. {recipe.Instructions}";
        }).ToArray();
        var generated = await embeddingGenerator.GenerateAsync(texts, cancellationToken: cancellationToken);
        if (generated.Count != recipesWithoutEmbeddings.Length)
        {
            throw new InvalidOperationException("Gemini returned an unexpected number of recipe embeddings.");
        }

        for (var index = 0; index < recipesWithoutEmbeddings.Length; index++)
        {
            var vector = generated[index].Vector.ToArray();
            if (vector.Length != EmbeddingDimensions)
            {
                throw new InvalidOperationException(
                    $"Gemini returned a {vector.Length}-dimension embedding; expected {EmbeddingDimensions}.");
            }

            recipesWithoutEmbeddings[index].Embedding = vector;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static string BuildPrompt(
        Recipe recipe,
        IReadOnlyList<Ingredient> ingredients,
        IReadOnlyList<string> availableNames,
        IReadOnlyList<string> optionalMissing)
    {
        var ingredientMap = ingredients.ToDictionary(ingredient => ingredient.Id);
        var recipeIngredients = recipe.RecipeIngredients
            .Where(item => ingredientMap.ContainsKey(item.IngredientId))
            .Select(item =>
            {
                var ingredient = ingredientMap[item.IngredientId];
                var status = availableNames.Contains(ingredient.NormalizedName, StringComparer.Ordinal)
                    ? "available"
                    : item.IsOptional ? "optional and missing" : "not listed as available";
                return $"- {item.QuantityInGrams:0.#} g {ingredient.Name} ({status})";
            });

        return $"""
            Write clear, numbered, step-by-step cooking instructions for this Pakistani home recipe.
            Do not claim that unavailable ingredients are present. You may suggest substitutions only when sensible.
            Explicitly identify each missing optional ingredient as optional and do not make it sound required.

            Recipe: {recipe.Title}
            Description: {recipe.Description}
            Servings: {recipe.Servings}
            User's leftover ingredients: {string.Join(", ", availableNames)}
            Recipe ingredients:
            {string.Join(Environment.NewLine, recipeIngredients)}
            Missing optional ingredients: {(optionalMissing.Count == 0 ? "none" : string.Join(", ", optionalMissing))}
            Stored instructions for factual context:
            {recipe.Instructions}
            """;
    }
}
