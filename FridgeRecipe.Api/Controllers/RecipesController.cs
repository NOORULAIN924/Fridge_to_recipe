using System.Security.Claims;
using FridgeRecipe.Api.Contracts;
using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.UseCases;
using FridgeRecipe.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FridgeRecipe.Api.Controllers;

/// <summary>Searches, lists, and retrieves recipes.</summary>
[ApiController]
[Route("api/recipes")]
public sealed class RecipesController(
    SearchRecipesUseCase searchRecipesUseCase,
    IRecipeCatalogService recipeCatalogService) : ControllerBase
{
    /// <summary>Returns ranked recipe matches for the supplied ingredients.</summary>
    [HttpPost("search")]
    [ProducesResponseType(typeof(IReadOnlyList<RecipeMatchDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<RecipeMatchDto>>> Search(
        [FromBody] SearchRecipesRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Ingredients.Any(ingredient =>
                string.IsNullOrWhiteSpace(ingredient) || ingredient.Length > 100))
        {
            ModelState.AddModelError(
                nameof(request.Ingredients),
                "Each ingredient must contain between 1 and 100 non-whitespace characters.");
            return ValidationProblem(ModelState);
        }

        var userId = User.FindFirstValue("sub")
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? "anonymous";
        var searchRequest = new RecipeSearchRequest(userId, request.Ingredients, request.MaxResults);
        var matches = await searchRecipesUseCase.ExecuteAsync(searchRequest, cancellationToken);
        return Ok(matches);
    }

    /// <summary>Returns full recipe details by ID.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(RecipeDetailsResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecipeDetailsResponse>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var recipe = await recipeCatalogService.GetRecipeByIdAsync(id, cancellationToken);
        return recipe is null ? NotFound() : Ok(recipe);
    }

    /// <summary>Returns recipes filtered by title, ingredient, and maximum preparation time.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RecipeSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<RecipeSummaryResponse>>> GetAll(
        [FromQuery] string? title,
        [FromQuery] string? ingredient,
        [FromQuery] int? maxPrepMinutes,
        CancellationToken cancellationToken)
    {
        if (maxPrepMinutes is <= 0)
        {
            ModelState.AddModelError(nameof(maxPrepMinutes), "Must be greater than zero.");
            return ValidationProblem(ModelState);
        }

        var recipes = await recipeCatalogService.GetRecipesAsync(
            title,
            ingredient,
            maxPrepMinutes,
            cancellationToken);
        return Ok(recipes);
    }
}
