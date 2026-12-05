using IntC.DriverMvvm.Core.Chargers;

namespace IntC.DriverMvvm.Core.Tests;

/// <summary>The server, as the tests want it: canned chargers, or no network at all.</summary>
internal sealed class FakeChargingApi : IChargingApi
{
    public static readonly NearbyCharger Depot =
        new("OHM-SLC-0042", "Salt Lake bus depot", 0.4, 2, [1, 2]);

    public static readonly NearbyCharger Library =
        new("OHM-SLC-0107", "City library car park", 1.9, 2, []);

    public IReadOnlyList<NearbyCharger> Nearby { get; init; } = [Depot, Library];

    public bool Unreachable { get; init; }

    /// <summary>Lets a test hold the start request in flight until it completes this.</summary>
    public TaskCompletionSource<bool> StartAnswer { get; } = new();

    public List<(string ConnectorId, decimal SpendCap)> StartRequests { get; } = [];

    public Task<IReadOnlyList<NearbyCharger>> FindNearbyAsync(
        CancellationToken cancellationToken) =>
        Unreachable
            ? Task.FromException<IReadOnlyList<NearbyCharger>>(new HttpRequestException())
            : Task.FromResult(Nearby);

    public Task<bool> StartChargingAsync(
        string connectorId, decimal spendCap, CancellationToken cancellationToken)
    {
        StartRequests.Add((connectorId, spendCap));
        return Unreachable
            ? Task.FromException<bool>(new HttpRequestException())
            : StartAnswer.Task;
    }
}
