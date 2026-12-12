using FridgeRecipe.Application.DTOs;
using Microsoft.AspNetCore.SignalR.Client;

namespace FridgeRecipe.WebDashboard.Services;

public sealed class DashboardSignalRClient(
    ApiClientService apiClientService,
    ILogger<DashboardSignalRClient> logger) : IAsyncDisposable
{
    private HubConnection? _connection;

    public string ConnectionState { get; private set; } = "Disconnected";
    public event Action<string>? ConnectionStateChanged;
    public event Action<DashboardStatsDto>? DashboardUpdated;
    public event Action<string>? ExpiryAlert;
    public event Action<string>? ActivityUpdated;

    public async Task StartAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is not null)
        {
            return;
        }

        var hubUrl = new Uri(apiClientService.ApiBaseAddress, "/hubs/dashboard");
        _connection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                options.AccessTokenProvider = apiClientService.GetAccessTokenAsync;
            })
            .WithAutomaticReconnect()
            .Build();
        _connection.On<DashboardStatsDto>("DashboardUpdated", stats => DashboardUpdated?.Invoke(stats));
        _connection.On<string>("ExpiryAlert", message => ExpiryAlert?.Invoke(message));
        _connection.On<string>("InventoryActivity", message => ActivityUpdated?.Invoke(message));
        _connection.Reconnecting += _ =>
        {
            SetState("Reconnecting");
            return Task.CompletedTask;
        };
        _connection.Reconnected += _ =>
        {
            SetState("Connected");
            return Task.CompletedTask;
        };
        _connection.Closed += exception =>
        {
            if (exception is not null)
            {
                logger.LogWarning(exception, "Dashboard live connection closed.");
            }

            SetState("Disconnected");
            return Task.CompletedTask;
        };

        try
        {
            await _connection.StartAsync(cancellationToken);
            SetState("Connected");
        }
        catch (Exception exception) when (exception is HttpRequestException or InvalidOperationException)
        {
            logger.LogWarning(exception, "Dashboard live connection could not be established.");
            SetState("Disconnected");
        }
    }

    public async Task RestartAsync(CancellationToken cancellationToken = default)
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
            _connection = null;
        }

        await StartAsync(cancellationToken);
    }

    public Task NotifyInventoryChangedAsync(string message)
    {
        if (_connection?.State != HubConnectionState.Connected)
        {
            throw new InvalidOperationException("The dashboard live connection is not connected.");
        }

        return _connection.InvokeAsync("PublishInventoryActivity", message);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.DisposeAsync();
        }
    }

    private void SetState(string state)
    {
        ConnectionState = state;
        ConnectionStateChanged?.Invoke(state);
    }
}
