using Microsoft.AspNetCore.SignalR;
using PCBridge.Server.Hubs;

namespace PCBridge.Server.Services;

public class MessageBridgeService : IHostedService
{
    private readonly ILogger<MessageBridgeService> _logger;
    private readonly IHubContext<MessageBridgeHub> _hubContext;

    public MessageBridgeService(
        ILogger<MessageBridgeService> logger,
        IHubContext<MessageBridgeHub> hubContext)
    {
        _logger = logger;
        _hubContext = hubContext;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("KeyBridge Server starting...");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("KeyBridge Server stopping...");
        return Task.CompletedTask;
    }
}