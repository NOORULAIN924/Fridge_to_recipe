using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.Interfaces;

namespace FridgeRecipe.Application.UseCases;

public sealed class GetDashboardStatsUseCase(
    IActivityRepository activityRepository,
    ICacheService cacheService)
{
    private const string CacheKey = "dashboard-stats";

    public async Task<DashboardStatsDto> ExecuteAsync(CancellationToken cancellationToken = default)
    {
        var cached = await cacheService.GetAsync<DashboardStatsDto>(CacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var stats = await activityRepository.GetDashboardStatsAsync(cancellationToken);
        await cacheService.SetAsync(CacheKey, stats, TimeSpan.FromMinutes(1), cancellationToken);
        return stats;
    }
}
