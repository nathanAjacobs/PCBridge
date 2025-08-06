using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PCBridge.Server.Hubs;
using PCBridge.Server.Services;

var host = WebApplication.CreateBuilder();

host.Services.AddSignalR();
host.Services.AddHostedService<MessageBridgeService>();

var app = host.Build();

app.UseRouting();
app.MapHub<MessageBridgeHub>("/messageBridgeHub");

app.Run();