namespace IntD.Api;

/// <summary>
/// Ohmline's charger status service, as a skeleton to run in a container, on a VM, on Container
/// Apps and on AKS (Interlude D). Standalone: it references nothing in src/.
/// </summary>
public static class ChargerStatusApp
{
    public static WebApplication Create(
        string[] args, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder);

        // Key Vault first: every setting read below, the telemetry's included, may come from it.
        builder.AddKeyVaultIfConfigured();
        builder.AddServiceDefaults();
        builder.Services.AddHealthChecks()
            .AddCheck<StatusFeedKeyCheck>("status-feed-key");
        builder.Services.AddSingleton<Depot>();

        var app = builder.Build();
        app.MapDefaultEndpoints();
        app.MapChargerEndpoints();
        app.MapJourneyEndpoints();
        return app;
    }
}
