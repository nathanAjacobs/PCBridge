using Microsoft.AspNetCore.SignalR.Client;
using SharpHook;
using SharpHook.Data;
using SharpHook.Reactive;

namespace PCBridge.Client.Services;

public enum ConnectionStatus
{
    Disconnected,
    Connecting,
    Connected,
    Reconnecting
}

public readonly struct ConnectionStatusChangedEventArgs
{
    public required ConnectionStatus Status { get; init; }
    public string? Message { get; init; }
}

public class MessageConnection : BackgroundService
{
    private readonly HubConnection _hubConnection;
    private readonly string _serverUrl;
    private readonly ILogger _logger;

    private ConnectionStatus _status = ConnectionStatus.Disconnected;

    public string ServerUrl => _serverUrl;
    public ConnectionStatus Status => _status;


    public event Action<ConnectionStatusChangedEventArgs>? ConnectionStatusChanged;
    public event Action<string>? MessageReceived;

    public MessageConnection(string serverUrl, ILogger<MessageConnection> logger)
    {
        _serverUrl = serverUrl;
        _logger = logger;

        _hubConnection = new HubConnectionBuilder()
            .WithUrl($"{_serverUrl}/messageBridgeHub")
            .WithAutomaticReconnect(new[] { TimeSpan.Zero, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5) })
            .ConfigureLogging(logging => logging.AddConsole())
            .Build();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await SetupSignalRConnectionAsync(stoppingToken);

        // Keep the service running until cancellation is requested
        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        if (_hubConnection != null)
        {
            await _hubConnection.DisposeAsync();
        }
        await base.StopAsync(cancellationToken);
    }

    private async Task SetupSignalRConnectionAsync(CancellationToken cancellationToken)
    {
        _hubConnection.Reconnected += _ =>
        {
            UpdateConnectionStatus(ConnectionStatus.Connected);
            return Task.CompletedTask;
        };

        _hubConnection.Reconnecting += _ =>
        {
            UpdateConnectionStatus(ConnectionStatus.Reconnecting);
            return Task.CompletedTask;
        };

        _hubConnection.Closed += _ =>
        {
            UpdateConnectionStatus(ConnectionStatus.Disconnected);
            return Task.CompletedTask;
        };

        _hubConnection.On<string>("ReceiveMessage", message =>
        {
            _logger.LogInformation("Received message: {Message}", message);

            MessageReceived?.Invoke(message);
        });

        try
        {
            await _hubConnection.StartAsync(cancellationToken);
            UpdateConnectionStatus(ConnectionStatus.Connected);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error connecting to hub");
            UpdateConnectionStatus(ConnectionStatus.Disconnected, ex.Message);
        }
    }

    private void UpdateConnectionStatus(ConnectionStatus status, string? message = null)
    {
        _status = status;
        ConnectionStatusChanged?.Invoke(new ConnectionStatusChangedEventArgs()
        {
            Status = status,
            Message = message
        });
    }

    public void BroadcastMessage(string message)
    {
        if (_hubConnection.State == HubConnectionState.Connected)
        {
            _hubConnection.SendAsync("BroadcastMessage", message);
        }
        else
        {
            _logger.LogWarning("Cannot send message, not connected to hub");
        }
    }
}