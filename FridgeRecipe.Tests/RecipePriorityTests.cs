using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Domain.Entities;
using FridgeRecipe.Domain.Services;
using FridgeRecipe.SharedUI.Services;

namespace FridgeRecipe.Tests;

public sealed class RecipePriorityTests
{
    [Fact]
    public void RecipeMatcher_returns_matched_and_missing_required_ingredients()
    {
        var matcher = new RecipeMatcher(new IngredientNormalizer());
        var recipe = new Recipe
        {
            Servings = 2,
            RecipeIngredients =
            [
                new RecipeIngredient { IngredientId = 1 },
                new RecipeIngredient { IngredientId = 2 },
                new RecipeIngredient { IngredientId = 3, IsOptional = true }
            ]
        };
        var ingredients = new Dictionary<int, Ingredient>
        {
            [1] = new() { Id = 1, Name = "Onion", NormalizedName = "onion" },
            [2] = new() { Id = 2, Name = "Potato", NormalizedName = "potato" },
            [3] = new() { Id = 3, Name = "Cilantro", NormalizedName = "cilantro" }
        };

        var match = matcher.Match(recipe, ingredients, ["onions"]);

        Assert.Equal(["onion"], match.MatchedIngredients);
        Assert.Equal(["potato"], match.MissingIngredients);
        Assert.Equal(50m, match.MatchPercentage);
    }

    [Fact]
    public void Priority_score_increases_for_each_matched_expiring_ingredient_and_caps_at_100()
    {
        var recipe = new RecipeMatchDto(
            1, "Greens bowl", "A bowl", "Cook", 15, 2, 84,
            ["spinach", "tomato"], [], 4, 2, 300, 18, 30, 8, []);

        Assert.Equal(92m, RecipePriorityScorer.Score(recipe, ["spinach"]));
        Assert.Equal(100m, RecipePriorityScorer.Score(recipe, ["spinach", "tomato"]));
        Assert.Equal(84m, RecipePriorityScorer.Score(recipe, ["onion"]));
    }
}
