var builder = DistributedApplication.CreateBuilder(args);

var server = builder.AddProject<Projects.PCBridge_Server>("pcbridge-server");

builder.AddProject<Projects.PCBridge_Client>("pcbridge-client")
    .WithReference(server);

builder.AddProject<Projects.PCBridge_Client>("pcbridge-client-2", "https-2")
    .WithReference(server);

builder.Build().Run();
