using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace IntD.Api.Tests;

/// <summary>The real host on a free port, with a test's settings, and a client.</summary>
public sealed class RunningApp : IAsyncDisposable
{
    private RunningApp(WebApplication app, HttpClient http) => (App, Http) = (app, http);

    public WebApplication App { get; }

    public HttpClient Http { get; }

    public static async Task<RunningApp> StartAsync(params (string Key, string Value)[] settings)
    {
        var app = ChargerStatusApp.Create(
            ["--urls", "http://127.0.0.1:0"],
            builder =>
            {
                builder.Configuration.AddInMemoryCollection(
                    settings.Select(s => KeyValuePair.Create(s.Key, (string?)s.Value)));
                // Telemetry the exporter cannot send stays in memory, not in /var/tmp.
                builder.Services.Configure<AzureMonitorExporterOptions>(azureMonitor =>
                    azureMonitor.DisableOfflineStorage = true);
            });
        await app.StartAsync(TestContext.Current.CancellationToken);
        return new RunningApp(app, new HttpClient { BaseAddress = new Uri(app.Urls.Single()) });
    }

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        await App.DisposeAsync();
    }
}
