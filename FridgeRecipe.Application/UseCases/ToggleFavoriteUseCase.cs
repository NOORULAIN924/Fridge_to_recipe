using FridgeRecipe.Application.Interfaces;
using FridgeRecipe.Domain.Entities;

namespace FridgeRecipe.Application.UseCases;

public sealed class ToggleFavoriteUseCase(IActivityRepository activityRepository)
{
    public async Task<bool> ExecuteAsync(
        string userId,
        int recipeId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException("A user ID is required.", nameof(userId));
        }

        var existingFavorite = await activityRepository.GetFavoriteAsync(userId, recipeId, cancellationToken);
        if (existingFavorite is not null)
        {
            await activityRepository.RemoveFavoriteAsync(existingFavorite, cancellationToken);
            return false;
        }

        await activityRepository.AddFavoriteAsync(new FavoriteRecipe
        {
            UserId = userId,
            RecipeId = recipeId,
            SavedAt = DateTimeOffset.UtcNow
        }, cancellationToken);
        return true;
    }
}
