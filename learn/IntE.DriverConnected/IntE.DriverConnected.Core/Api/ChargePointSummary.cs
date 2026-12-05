namespace IntE.DriverConnected.Core.Api;

/// <summary>
/// One charge point as the Find a charger screen shows it: where it is, and how many of its
/// connectors were available when the server answered.
/// </summary>
public sealed record ChargePointSummary(
    string Id,
    string Name,
    double Latitude,
    double Longitude,
    int AvailableConnectors,
    int Connectors);
