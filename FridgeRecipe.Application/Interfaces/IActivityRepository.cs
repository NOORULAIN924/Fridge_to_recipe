using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Domain.Entities;

namespace FridgeRecipe.Application.Interfaces;

public interface IActivityRepository
{
    Task RecordSearchAsync(SearchHistory searchHistory, CancellationToken cancellationToken = default);
    Task<FavoriteRecipe?> GetFavoriteAsync(
        string userId,
        int recipeId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FavoriteRecipe>> GetFavoritesAsync(
        string userId,
        CancellationToken cancellationToken = default);

    Task AddFavoriteAsync(FavoriteRecipe favorite, CancellationToken cancellationToken = default);
    Task RemoveFavoriteAsync(FavoriteRecipe favorite, CancellationToken cancellationToken = default);
    Task<DashboardStatsDto> GetDashboardStatsAsync(CancellationToken cancellationToken = default);
}
