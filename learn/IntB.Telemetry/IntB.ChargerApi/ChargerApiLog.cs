namespace IntB.ChargerApi;

/// <summary>
/// Each log message declared once. The generated methods check the level first, and record
/// every placeholder as a named property under a stable event id.
/// </summary>
internal static partial class ChargerApiLog
{
    [LoggerMessage(1001, LogLevel.Information,
        "Session {SessionId} started on {ConnectorId} by {StartMethod}")]
    public static partial void SessionStarted(
        this ILogger log, string sessionId, string connectorId, StartMethod startMethod);

    [LoggerMessage(1002, LogLevel.Warning,
        "Start refused on {ConnectorId}: the connector is {Status}")]
    public static partial void StartRefused(
        this ILogger log, string connectorId, ConnectorStatus status);

    [LoggerMessage(1003, LogLevel.Information, "No connector {ConnectorId} is known here")]
    public static partial void UnknownConnector(this ILogger log, string connectorId);
}
