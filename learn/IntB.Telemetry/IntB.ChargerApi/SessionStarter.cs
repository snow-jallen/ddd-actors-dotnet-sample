namespace IntB.ChargerApi;

public sealed record StartedSession(string SessionId, string ConnectorId);

/// <summary>Starts a session on a connector, and says so in all three signals.</summary>
public sealed class SessionStarter(
    ChargerBoard board, SessionMetrics metrics, ILogger<SessionStarter> logger)
{
    public (StartOutcome Outcome, StartedSession? Session) Start(
        string chargePointId, int connector, StartMethod startedBy)
    {
        var connectorId = ChargerBoard.ConnectorId(chargePointId, connector);

        // A span inside the request's span: ids are welcome here, and in logs.
        using var span = ChargerStatusDiagnostics.ActivitySource.StartActivity("start session");
        span?.SetTag("ohmline.connector.id", connectorId);

        // Every log written inside this block carries ChargePointId as a property.
        using var scope = logger.BeginScope("Charge point {ChargePointId}", chargePointId);

        var outcome = board.TryStart(chargePointId, connector);
        switch (outcome)
        {
            case StartOutcome.Started:
                var session = new StartedSession(Guid.CreateVersion7().ToString(), connectorId);
                span?.SetTag("ohmline.session.id", session.SessionId);
                metrics.SessionStarted(startedBy);
                logger.SessionStarted(session.SessionId, connectorId, startedBy);
                return (outcome, session);
            case StartOutcome.Occupied:
                logger.StartRefused(connectorId, ConnectorStatus.Occupied);
                return (outcome, null);
            default:
                logger.UnknownConnector(connectorId);
                return (outcome, null);
        }
    }
}
