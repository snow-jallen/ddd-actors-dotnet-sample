namespace IntA.DriverPrototype.Core;

/// <summary>
/// What the driver sees about one connector. The names follow the glossary; the real driver app
/// (Chapter 19) reads them from the server, the prototype from <see cref="NearbyChargers"/>.
/// </summary>
public enum ConnectorStatus { Available, Reserved, Occupied, Faulted, Unavailable }

public sealed record ConnectorSummary(string ConnectorId, ConnectorStatus Status, int MaxPowerKw)
{
    public bool IsAvailable => Status == ConnectorStatus.Available;
}

/// <summary>One row of <i>Find a charger</i>: a charge point near the driver.</summary>
public sealed record ChargerSummary(
    string ChargePointId,
    string DisplayName,
    double DistanceKm,
    decimal PricePerKwh,
    IReadOnlyList<ConnectorSummary> Connectors)
{
    public int AvailableConnectors => Connectors.Count(c => c.IsAvailable);

    /// <summary>Availability in words, never by colour alone (section A.5).</summary>
    public string AvailabilityText => AvailableConnectors switch
    {
        0 => "No connector free",
        1 when Connectors.Count == 1 => "Free",
        var free => $"{free} of {Connectors.Count} connectors free",
    };
}
