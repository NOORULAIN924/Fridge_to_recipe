using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Domain.Entities;
using FridgeRecipe.Domain.Services;
using FridgeRecipe.Infrastructure.AI;
using FridgeRecipe.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace FridgeRecipe.Tests;

public sealed class SemanticKernelRagServiceTests
{
    [Fact]
    public async Task Empty_Gemini_key_returns_ranked_stored_recipes_without_calling_Gemini()
    {
        var recipe = new Recipe
        {
            Id = 7,
            Title = "Potato and onion hash",
            Description = "A quick skillet meal.",
            Instructions = "Cook the vegetables in a skillet.",
            PrepMinutes = 15,
            Servings = 2,
            RecipeIngredients =
            [
                new RecipeIngredient { RecipeId = 7, IngredientId = 1 },
                new RecipeIngredient { RecipeId = 7, IngredientId = 2 }
            ]
        };
        var onion = new Ingredient { Id = 1, Name = "Onion", NormalizedName = "onion" };
        var potato = new Ingredient { Id = 2, Name = "Potato", NormalizedName = "potato" };
        var recipeRepository = new Mock<IRecipeRepository>();
        recipeRepository
            .Setup(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Recipe>)[recipe]);
        var ingredientRepository = new Mock<IIngredientRepository>();
        ingredientRepository
            .Setup(repository => repository.GetByIdsAsync(
                It.IsAny<IReadOnlyCollection<int>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyList<Ingredient>)[onion, potato]);

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var dbContext = new AppDbContext(options);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Gemini:ApiKey"] = string.Empty })
            .Build();
        var normalizer = new IngredientNormalizer();
        var service = new SemanticKernelRagService(
            configuration,
            dbContext,
            recipeRepository.Object,
            ingredientRepository.Object,
            normalizer,
            new RecipeMatcher(normalizer),
            NullLogger<SemanticKernelRagService>.Instance);

        var result = await service.GenerateRecipesAsync(
            new RecipeSearchRequest("test-user", ["onion"], 10));

        var generated = Assert.Single(result);
        Assert.Equal(recipe.Id, generated.Id);
        Assert.Equal(recipe.Instructions, generated.Instructions);
        recipeRepository.Verify(repository => repository.GetAllAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
