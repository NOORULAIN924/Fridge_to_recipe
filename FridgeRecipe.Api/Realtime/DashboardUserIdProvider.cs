using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;

namespace FridgeRecipe.Api.Realtime;

internal sealed class DashboardUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) =>
        connection.User?.FindFirstValue("sub")
        ?? connection.User?.FindFirstValue(ClaimTypes.NameIdentifier);
}
