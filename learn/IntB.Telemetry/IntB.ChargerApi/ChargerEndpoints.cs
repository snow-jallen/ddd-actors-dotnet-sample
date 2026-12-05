using Microsoft.AspNetCore.Http.HttpResults;

namespace IntB.ChargerApi;

/// <summary>What a driver's app or the charger sends to start a session.</summary>
public sealed record StartSessionRequest(int Connector, StartMethod StartedBy);

public static class ChargerEndpoints
{
    public static IEndpointRouteBuilder MapChargerEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/chargers/{id}", GetCharger);
        endpoints.MapPost("/chargers/{id}/sessions", StartSession);
        return endpoints;
    }

    private static Results<Ok<ChargerView>, NotFound> GetCharger(string id, ChargerBoard board) =>
        board.Find(id) is { } charger ? TypedResults.Ok(charger) : TypedResults.NotFound();

    private static Results<Created<StartedSession>, NotFound, ProblemHttpResult> StartSession(
        string id, StartSessionRequest request, SessionStarter starter) =>
        starter.Start(id, request.Connector, request.StartedBy) switch
        {
            // The session has no address of its own yet; the charger's status shows it.
            (StartOutcome.Started, { } session) =>
                TypedResults.Created($"/chargers/{id}", session),
            (StartOutcome.Occupied, _) => TypedResults.Problem(
                "The connector already has a session.",
                statusCode: StatusCodes.Status409Conflict),
            _ => TypedResults.NotFound(),
        };
}
