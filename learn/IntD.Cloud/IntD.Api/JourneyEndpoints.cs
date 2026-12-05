using Microsoft.AspNetCore.Http.HttpResults;

namespace IntD.Api;

/// <summary>
/// POST /journeys: the driver prototype's Start charging button (Interlude E). The command id in
/// the body makes a resend safe: a known id gets its first answer again, and nothing starts twice.
/// </summary>
public static class JourneyEndpoints
{
    extension(WebApplication app)
    {
        public WebApplication MapJourneyEndpoints()
        {
            app.MapPost("/journeys", Start);
            return app;
        }
    }

    private static Results<Accepted<StartAccepted>, ValidationProblem, NotFound, ProblemHttpResult>
        Start(StartChargingRequest start, IConfiguration configuration, Depot depot)
    {
        if (configuration[StatusFeed.ApiKeyKey] is not { Length: > 0 })
        {
            return ChargerEndpoints.NoFeedKey();
        }

        if (Validate(start) is { Count: > 0 } errors)
        {
            return TypedResults.ValidationProblem(errors);
        }

        return depot.Start(start.CommandId, start.ConnectorId!) switch
        {
            StartOutcome.Started =>
                TypedResults.Accepted((string?)null, new StartAccepted(start.CommandId, 1)),
            StartOutcome.UnknownConnector => TypedResults.NotFound(),
            StartOutcome.Reserved => Refused("Connector reserved", "connector-reserved"),
            _ => Refused("Connector busy", "connector-busy"),
        };
    }

    /// <summary>A 409 problem with Ohmline's code, which the app turns into a sentence.</summary>
    private static ProblemHttpResult Refused(string title, string code) =>
        TypedResults.Problem(
            title: title, statusCode: 409, extensions: new Dictionary<string, object?>
            {
                ["code"] = code,
            });

    private static Dictionary<string, string[]> Validate(StartChargingRequest start)
    {
        var errors = new Dictionary<string, string[]>();
        if (start.CommandId == Guid.Empty)
        {
            errors["CommandId"] = ["Make a command id at the tap and send it with every try."];
        }

        if (string.IsNullOrWhiteSpace(start.ConnectorId))
        {
            errors["ConnectorId"] = ["Choose a connector."];
        }

        if (start.SpendCapAmount is < 1 or > 500 || start.Currency is not "USD")
        {
            errors["SpendCapAmount"] = ["The spend cap must be between 1 and 500 USD."];
        }

        return errors;
    }
}

/// <summary>The body of POST /journeys, with the same names as the driver prototype's.</summary>
public sealed record StartChargingRequest(
    Guid CommandId,
    string? ConnectorId,
    decimal SpendCapAmount,
    string? Currency);

/// <summary>The 202: the command was taken, and the journey is at this version.</summary>
public sealed record StartAccepted(Guid CommandId, long Version);
