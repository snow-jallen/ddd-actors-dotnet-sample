namespace IntA.DriverPrototype.Core;

/// <summary>
/// The prototype's stand-in for the server: three charge points near the bus depot. A paper
/// prototype has fake data too; this one is just typed.
/// </summary>
public static class NearbyChargers
{
    public static IReadOnlyList<ChargerSummary> Sample { get; } =
    [
        new("OHM-SLC-0042", "Bus depot, bay 2", 0.4, 0.42m,
        [
            new("OHM-SLC-0042/1", ConnectorStatus.Occupied, 50),
            new("OHM-SLC-0042/2", ConnectorStatus.Available, 50),
        ]),
        new("OHM-SLC-0043", "Bus depot, bay 3", 0.4, 0.42m,
        [
            new("OHM-SLC-0043/1", ConnectorStatus.Available, 50),
            new("OHM-SLC-0043/2", ConnectorStatus.Available, 50),
        ]),
        new("OHM-SLC-0107", "Library car park, level 1", 1.8, 0.39m,
        [
            new("OHM-SLC-0107/1", ConnectorStatus.Faulted, 22),
            new("OHM-SLC-0107/2", ConnectorStatus.Occupied, 22),
        ]),
    ];
}
