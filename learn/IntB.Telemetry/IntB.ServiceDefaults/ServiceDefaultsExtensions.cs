using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

// The template's namespace: every host already imports it, so AddServiceDefaults needs no using.
namespace Microsoft.Extensions.Hosting;

/// <summary>
/// The defaults every service shares, in the shape of Aspire's ServiceDefaults template. Each
/// host calls <see cref="AddServiceDefaults{TBuilder}"/> once while it builds and
/// <see cref="MapDefaultEndpoints"/> once after.
/// </summary>
public static class ServiceDefaultsExtensions
{
    /// <summary>Every source and meter whose name matches. Nothing else is recorded.</summary>
    public const string OhmlineTelemetry = "Ohmline.*";

    /// <summary>The tag of the checks <see cref="AlivePath"/> runs: never a dependency.</summary>
    public const string LiveTag = "live";

    public const string AlivePath = "/alive";

    public const string HealthPath = "/health";

    /// <summary>Where the exporter sends to. Aspire sets it for every project it runs.</summary>
    public const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.ConfigureOpenTelemetry();
        builder.Services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy(), [LiveTag]);
        builder.Services.AddServiceDiscovery();
        builder.Services.ConfigureHttpClientDefaults(http =>
        {
            http.AddStandardResilienceHandler();
            http.AddServiceDiscovery();
        });
        return builder;
    }

    public static TBuilder ConfigureOpenTelemetry<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });

        var telemetry = builder.Services.AddOpenTelemetry()
            .WithTracing(tracing => tracing
                .AddSource(OhmlineTelemetry)
                .AddAspNetCoreInstrumentation(aspNetCore =>
                    aspNetCore.Filter = context => !IsProbe(context.Request.Path))
                .AddHttpClientInstrumentation())
            .WithMetrics(metrics => metrics
                .AddMeter(OhmlineTelemetry)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation());

        if (!string.IsNullOrWhiteSpace(builder.Configuration[OtlpEndpointKey]))
        {
            // Logs, metrics and traces, all three, to OTEL_EXPORTER_OTLP_ENDPOINT.
            telemetry.UseOtlpExporter();
        }

        return builder;
    }

    /// <summary>
    /// <c>/alive</c> runs only the checks tagged <see cref="LiveTag"/>: can the process work at
    /// all? <c>/health</c> runs every check: should it be sent work now? Mapped in every
    /// environment, where the template maps them in Development only, because Kubernetes
    /// probes them in production (Interlude D). They answer with a status word and nothing more.
    /// </summary>
    public static WebApplication MapDefaultEndpoints(this WebApplication app)
    {
        app.MapHealthChecks(HealthPath);
        app.MapHealthChecks(AlivePath, new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(LiveTag),
        });
        return app;
    }

    /// <summary>Probes arrive every few seconds and say nothing about a charge: no trace.</summary>
    private static bool IsProbe(PathString path) =>
        path.StartsWithSegments(HealthPath) || path.StartsWithSegments(AlivePath);
}
