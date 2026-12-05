using Aspire.Hosting.Dotnet;

// The charger status service and the Aspire dashboard, from one command (Interlude B).
var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject(
        "charger-api", "../IntB.ChargerApi/IntB.ChargerApi.csproj",
        o => o.ExcludeLaunchProfile = true)
    .WithHttpEndpoint(port: 5280, name: "http")
    .WithHttpHealthCheck("/health");

builder.Build().Run();
