using FridgeRecipe.Application.DTOs;
using FridgeRecipe.Application.Interfaces;
using Microsoft.AspNetCore.SignalR;

namespace FridgeRecipe.Infrastructure.Realtime;

public sealed class SignalRDashboardNotifier(IHubContext<DashboardHub> hubContext) : IDashboardNotifier
{
    public Task NotifyDashboardUpdatedAsync(
        string userId,
        DashboardStatsDto stats,
        CancellationToken cancellationToken = default) =>
        hubContext.Clients.User(userId)
            .SendAsync("DashboardUpdated", stats, cancellationToken);
}
