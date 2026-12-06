using FridgeRecipe.Application.DTOs;

namespace FridgeRecipe.Application.Interfaces;

public interface IDashboardNotifier
{
    Task NotifyDashboardUpdatedAsync(
        string userId,
        DashboardStatsDto stats,
        CancellationToken cancellationToken = default);
}
