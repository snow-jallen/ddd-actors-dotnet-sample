using IntC.DriverMvvm.Core.Chargers;

namespace IntC.DriverMvvm.App.Platform;

/// <summary>
/// Canned answers in place of Ohmline's server, after a short delay so that the busy states
/// show. Interlude E replaces this adapter with one that calls the server over HTTP.
/// </summary>
public sealed class PrototypeChargingApi : IChargingApi
{
    private static readonly NearbyCharger[] Nearby =
    [
        new("OHM-SLC-0042", "Salt Lake bus depot", 0.4, 2, [1, 2]),
        new("OHM-SLC-0043", "Salt Lake bus depot", 0.4, 2, [2]),
        new("OHM-SLC-0107", "City library car park", 1.9, 2, []),
        new("OHM-SLC-0215", "Workplace garage, level 2", 3.2, 4, [1, 3, 4]),
    ];

    public async Task<IReadOnlyList<NearbyCharger>> FindNearbyAsync(
        CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(600), cancellationToken);
        return Nearby;
    }

    public async Task<bool> StartChargingAsync(
        string connectorId, decimal spendCap, CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken);
        return true;
    }
}
