namespace IntC.DriverMvvm.Core.Chargers;

/// <summary>
/// One row of the Find a charger list: a charge point near the driver and which of its
/// connectors are free right now. The prototype's server sends a list of these.
/// </summary>
public sealed record NearbyCharger(
    string ChargePointId,
    string SiteName,
    double DistanceKm,
    int ConnectorCount,
    IReadOnlyList<int> AvailableConnectors)
{
    public bool IsAvailable => AvailableConnectors.Count > 0;

    /// <summary>What the row says: <c>1 of 2 connectors available</c>.</summary>
    public string AvailabilityText =>
        $"{AvailableConnectors.Count} of {ConnectorCount} connectors available";

    public string DistanceText => $"{DistanceKm:0.0} km";

    /// <summary>The free connectors' ids, as printed on them: <c>OHM-SLC-0042/1</c>.</summary>
    public IEnumerable<string> AvailableConnectorIds =>
        AvailableConnectors.Select(number => $"{ChargePointId}/{number}");
}
