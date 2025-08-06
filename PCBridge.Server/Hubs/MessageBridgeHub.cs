using Microsoft.AspNetCore.SignalR;

namespace PCBridge.Server.Hubs;

public class MessageBridgeHub : Hub
{
    private readonly ILogger<MessageBridgeHub> _logger;

    public MessageBridgeHub(ILogger<MessageBridgeHub> logger)
    {
        _logger = logger;
    }

    public async Task BroadcastMessage(string message)
    {
        _logger.LogInformation("Broadcasting message: {message}", message);
        await Clients.Others.SendAsync("ReceiveMessage", message);
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation($"Client connected: {Context.ConnectionId}");
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation($"Client disconnected: {Context.ConnectionId}");
        await base.OnDisconnectedAsync(exception);
    }
}
