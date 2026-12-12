using System.Security.Claims;
using FridgeRecipe.Api.Contracts;
using FridgeRecipe.Api.Services;
using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Application.UseCases;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace FridgeRecipe.Api.Controllers;

/// <summary>Manages the authenticated user's favorite recipes.</summary>
[ApiController]
[Authorize]
[Route("api/favorites")]
public sealed class FavoritesController(
    IRecipeCatalogService recipeCatalogService,
    SaveFavoriteUseCase saveFavoriteUseCase,
    IBackgroundTaskQueue backgroundTaskQueue) : ControllerBase
{
    /// <summary>Saves a recipe to the authenticated user's favorites.</summary>
    [HttpPost("{recipeId:int}")]
    [ProducesResponseType(typeof(FavoriteSavedResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FavoriteSavedResponse>> Save(
        int recipeId,
        CancellationToken cancellationToken)
    {
        var recipe = await recipeCatalogService.GetRecipeByIdAsync(recipeId, cancellationToken);
        if (recipe is null)
        {
            return NotFound();
        }

        var userId = GetUserId();
        var wasAdded = await saveFavoriteUseCase.ExecuteAsync(userId, recipeId, cancellationToken);
        if (wasAdded)
        {
            await QueueDashboardUpdateAsync(userId, cancellationToken);
        }

        return Ok(new FavoriteSavedResponse(recipeId, true));
    }

    /// <summary>Returns the authenticated user's saved recipes.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<RecipeSummaryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<IReadOnlyList<RecipeSummaryResponse>>> GetAll(
        CancellationToken cancellationToken)
    {
        var favorites = await recipeCatalogService.GetFavoritesAsync(GetUserId(), cancellationToken);
        return Ok(favorites);
    }

    private string GetUserId() =>
        User.FindFirstValue("sub")
        ?? User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated token did not contain a subject.");

    private Task QueueDashboardUpdateAsync(string userId, CancellationToken cancellationToken) =>
        backgroundTaskQueue.QueueAsync(async (services, token) =>
        {
            var stats = await services.GetRequiredService<GetDashboardStatsUseCase>().ExecuteAsync(token);
            await services.GetRequiredService<IDashboardNotifier>()
                .NotifyDashboardUpdatedAsync(userId, stats, token);
        }, cancellationToken).AsTask();
}
