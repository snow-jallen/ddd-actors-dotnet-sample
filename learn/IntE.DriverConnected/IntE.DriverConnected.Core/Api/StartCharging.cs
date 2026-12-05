namespace IntE.DriverConnected.Core.Api;

/// <summary>
/// The body of <c>POST /journeys</c>. <paramref name="CommandId"/> is made once, at the tap,
/// and every retry sends the same request with the same id (section 19.3).
/// </summary>
public sealed record StartChargingRequest(
    Guid CommandId,
    string ConnectorId,
    decimal SpendCapAmount,
    string Currency);

/// <summary>The server's 202: it took the command, and the journey is at this version.</summary>
public sealed record StartAccepted(Guid CommandId, long Version);
