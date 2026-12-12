using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace FridgeRecipe.Infrastructure.Realtime;

public sealed class DashboardHub : Hub
{
    [Authorize]
    public Task PublishInventoryActivity(string message, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(message) || message.Length > 240)
        {
            throw new HubException("Activity messages must contain 1 to 240 characters.");
        }

        var userId = Context.UserIdentifier;
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new HubException("The authenticated connection does not have a user ID.");
        }

        return Clients.User(userId).SendAsync("InventoryActivity", message, cancellationToken);
    }
}
