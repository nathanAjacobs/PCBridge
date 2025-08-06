using PCBridge.Client.Components;
using PCBridge.Client.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
                .AddInteractiveServerComponents();

// Add HttpClient for service discovery
builder.Services.AddHttpClient()
                .AddSingleton<KeyboardComboSimulatorService>()
                .AddSingleton<KeyboardComboListenerService>()
                .AddHostedService<KeyboardComboListenerService>(provider =>
{
    return provider.GetRequiredService<KeyboardComboListenerService>();
});

// Add to services configuration
builder.Services.AddSingleton<MessageConnection>(provider =>
{
    var logger = provider.GetRequiredService<ILogger<MessageConnection>>();
    var configuration = provider.GetRequiredService<IConfiguration>();
    
    

    // Get server URL from configuration
    // This will be set by Aspire when running in the Aspire host
    var serverUrl = configuration["services:pcbridge-server:https:0"] 
        ?? configuration["services:pcbridge-server:http:0"]
        ?? configuration["SignalRHubUrl"] 
        ?? "https://localhost:5001"; // Default fallback for local development

    logger.LogInformation("serverUrl: {ServerUrl}", serverUrl);

    return new MessageConnection($"{serverUrl}", logger);
});

builder.Services.AddHostedService(provider =>
                    provider.GetRequiredService<MessageConnection>()
                  );

builder.Services.AddSingleton<MessageRouterService>()
                .AddHostedService(provider =>
                    provider.GetRequiredService<MessageRouterService>()
                );

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    ;

app.Run();
