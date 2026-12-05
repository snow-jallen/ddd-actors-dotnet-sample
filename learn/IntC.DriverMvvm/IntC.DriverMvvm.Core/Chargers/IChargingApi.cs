namespace IntC.DriverMvvm.Core.Chargers;

/// <summary>
/// The port to Ohmline's server. The head supplies an adapter; Interlude E replaces the
/// prototype's canned answers with HTTP calls. Both methods may throw
/// <see cref="HttpRequestException"/> when the server cannot be reached.
/// </summary>
public interface IChargingApi
{
    Task<IReadOnlyList<NearbyCharger>> FindNearbyAsync(CancellationToken cancellationToken);

    /// <summary>Asks the server to start charging; true if it accepted the request.</summary>
    Task<bool> StartChargingAsync(
        string connectorId, decimal spendCap, CancellationToken cancellationToken);
}
