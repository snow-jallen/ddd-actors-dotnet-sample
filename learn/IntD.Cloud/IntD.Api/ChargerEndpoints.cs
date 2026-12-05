using Microsoft.AspNetCore.Http.HttpResults;

namespace IntD.Api;

public static class ChargerEndpoints
{
    /// <summary>The widest search the list answers, in kilometres.</summary>
    public const double MaxRadiusKm = 50;

    extension(WebApplication app)
    {
        public WebApplication MapChargerEndpoints()
        {
            app.MapGet("/chargers", GetNearby);
            app.MapGet("/chargers/{id}", GetStatus);
            return app;
        }
    }

    /// <summary>Every read goes to the vendor's feed: without its key, no answer.</summary>
    internal static ProblemHttpResult NoFeedKey() =>
        TypedResults.Problem("The status feed's key is not configured.", statusCode: 503);

    /// <summary>GET /chargers?lat=&amp;lon=&amp;radiusKm=, as the driver prototype asks.</summary>
    private static Results<Ok<List<ChargePointSummary>>, ValidationProblem, ProblemHttpResult>
        GetNearby(
            double lat, double lon, double radiusKm, IConfiguration configuration, Depot depot)
    {
        if (configuration[StatusFeed.ApiKeyKey] is not { Length: > 0 })
        {
            return NoFeedKey();
        }

        if (radiusKm is <= 0 or > MaxRadiusKm || Math.Abs(lat) > 90 || Math.Abs(lon) > 180)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["radiusKm"] = [$"Give a position and a radius of at most {MaxRadiusKm} km."],
            });
        }

        return TypedResults.Ok(depot.Near(lat, lon, radiusKm));
    }

    private static Results<Ok<ChargerStatus>, NotFound, ProblemHttpResult> GetStatus(
        string id, IConfiguration configuration, Depot depot, ILoggerFactory loggers)
    {
        if (configuration[StatusFeed.ApiKeyKey] is not { Length: > 0 } apiKey)
        {
            return NoFeedKey();
        }

        if (depot.Find(id) is not { } charger)
        {
            return TypedResults.NotFound();
        }

        var status = charger.AvailableConnectors > 0 ? "Available" : "Occupied";
        loggers.CreateLogger("IntD.Api.Chargers")
            .LogInformation("Status of {ChargePointId} read: {Status}", id, status);
        return TypedResults.Ok(new ChargerStatus(
            charger.Id, charger.Name, charger.Latitude, charger.Longitude,
            charger.AvailableConnectors, charger.Connectors, status,
            StatusFeed.Fingerprint(apiKey)));
    }
}

/// <summary>
/// What GET /chargers/{id} answers: the driver prototype's summary, the status, and the key's
/// fingerprint, never the key.
/// </summary>
public sealed record ChargerStatus(
    string Id,
    string Name,
    double Latitude,
    double Longitude,
    int AvailableConnectors,
    int Connectors,
    string Status,
    string FeedKeyFingerprint);
