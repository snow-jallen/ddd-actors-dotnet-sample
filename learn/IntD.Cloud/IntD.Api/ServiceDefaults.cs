using Azure.Monitor.OpenTelemetry.Exporter;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace IntD.Api;

/// <summary>
/// Interlude B's service defaults, in this service's own copy: logs, metrics and traces through
/// OpenTelemetry, and the two health endpoints. Interlude D adds one thing, a second exporter.
/// </summary>
public static class ServiceDefaults
{
    public const string AlivePath = "/alive";

    public const string HealthPath = "/health";

    /// <summary>The tag of the checks /alive runs: the process, never a dependency.</summary>
    public const string LiveTag = "live";

    /// <summary>Where Aspire's dashboard listens; Aspire sets it locally (Interlude B).</summary>
    public const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    /// <summary>
    /// Application Insights' connection string. In the cloud it comes from Key Vault, as the
    /// secret AzureMonitor--ConnectionString (section D.8); locally nothing sets it.
    /// </summary>
    public const string AzureMonitorKey = "AzureMonitor:ConnectionString";

    extension<TBuilder>(TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddServiceDefaults()
        {
            builder.ConfigureOpenTelemetry();
            builder.Services.AddHealthChecks()
                .AddCheck("self", () => HealthCheckResult.Healthy(), [LiveTag]);
            return builder;
        }

        public TBuilder ConfigureOpenTelemetry()
        {
            builder.Logging.AddOpenTelemetry(logging =>
            {
                logging.IncludeFormattedMessage = true;
                logging.IncludeScopes = true;
            });

            var telemetry = builder.Services.AddOpenTelemetry()
                .WithMetrics(metrics => metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation())
                .WithTracing(tracing => tracing
                    .AddAspNetCoreInstrumentation(aspNetCore =>
                        aspNetCore.Filter = context => !IsProbe(context.Request.Path))
                    .AddHttpClientInstrumentation());

            // On a laptop: the Aspire dashboard, over OTLP (Interlude B).
            if (!string.IsNullOrWhiteSpace(builder.Configuration[OtlpEndpointKey]))
            {
                telemetry.UseOtlpExporter();
            }

            // In the cloud: the same signals, to Application Insights (section D.8).
            if (builder.Configuration[AzureMonitorKey] is { Length: > 0 } connectionString)
            {
                telemetry.UseAzureMonitorExporter(azureMonitor =>
                    azureMonitor.ConnectionString = connectionString);
            }

            return builder;
        }
    }

    extension(WebApplication app)
    {
        /// <summary>
        /// /alive runs only the checks tagged live; /health runs them all. Mapped in every
        /// environment, not only in Development as Aspire's template maps them, because
        /// Kubernetes probes them in production (section D.5). Each answers only its status.
        /// </summary>
        public WebApplication MapDefaultEndpoints()
        {
            app.MapHealthChecks(HealthPath);
            app.MapHealthChecks(AlivePath, new HealthCheckOptions
            {
                Predicate = check => check.Tags.Contains(LiveTag),
            });
            return app;
        }
    }

    /// <summary>Probes come every few seconds and say nothing about a charger: no trace.</summary>
    private static bool IsProbe(PathString path) =>
        path.StartsWithSegments(AlivePath) || path.StartsWithSegments(HealthPath);
}
