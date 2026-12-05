namespace IntD.Api;

/// <summary>
/// A stand-in for the vendor's feed and for the charging context: three charge points and their
/// connectors, in memory. One per host, so every test starts from the same depot.
/// </summary>
public sealed class Depot
{
    private const string Available = "Available";

    private static readonly ChargePoint[] ChargePoints =
    [
        new("OHM-SLC-0042", "Bus depot, public bays", 40.7612, -111.8905, 2),
        new("OHM-SLC-0043", "Bus depot, fleet bay", 40.7609, -111.8921, 2),
        new("OHM-PVU-0007", "Provo, Center Street", 40.2338, -111.6585, 1),
    ];

    private readonly Lock _gate = new();

    private readonly Dictionary<string, string> _connectors = new()
    {
        ["OHM-SLC-0042/1"] = Available,
        ["OHM-SLC-0042/2"] = "Occupied",
        ["OHM-SLC-0043/1"] = "Occupied",
        ["OHM-SLC-0043/2"] = "Reserved",
        ["OHM-PVU-0007/1"] = Available,
    };

    /// <summary>The first answer to each command id; a resend gets it again (19.3).</summary>
    private readonly Dictionary<Guid, StartOutcome> _answers = [];

    public ChargePointSummary? Find(string id)
    {
        lock (_gate)
        {
            return ChargePoints.FirstOrDefault(point => point.Id == id) is { } found
                ? Summarize(found)
                : null;
        }
    }

    /// <summary>The charge points within the radius, nearest first.</summary>
    public List<ChargePointSummary> Near(double latitude, double longitude, double radiusKm)
    {
        lock (_gate)
        {
            return ChargePoints
                .Select(point =>
                    (point, km: Km(latitude, longitude, point.Latitude, point.Longitude)))
                .Where(nearby => nearby.km <= radiusKm)
                .OrderBy(nearby => nearby.km)
                .Select(nearby => Summarize(nearby.point))
                .ToList();
        }
    }

    /// <summary>Starts a journey at an available connector, once per command id.</summary>
    public StartOutcome Start(Guid commandId, string connectorId)
    {
        lock (_gate)
        {
            if (_answers.TryGetValue(commandId, out var first))
            {
                return first;
            }

            var outcome = _connectors.GetValueOrDefault(connectorId) switch
            {
                null => StartOutcome.UnknownConnector,
                Available => StartOutcome.Started,
                "Reserved" => StartOutcome.Reserved,
                _ => StartOutcome.Busy,
            };
            if (outcome is StartOutcome.Started)
            {
                _connectors[connectorId] = "Charging";
            }

            _answers[commandId] = outcome;
            return outcome;
        }
    }

    private ChargePointSummary Summarize(ChargePoint point)
    {
        var available = Enumerable.Range(1, point.Connectors)
            .Count(number => _connectors[$"{point.Id}/{number}"] == Available);
        return new ChargePointSummary(
            point.Id, point.Name, point.Latitude, point.Longitude, available, point.Connectors);
    }

    /// <summary>Great-circle distance in kilometres (haversine).</summary>
    private static double Km(double lat1, double lon1, double lat2, double lon2)
    {
        static double Radians(double degrees) => degrees * Math.PI / 180;
        var a = Math.Pow(Math.Sin(Radians(lat2 - lat1) / 2), 2)
            + Math.Cos(Radians(lat1)) * Math.Cos(Radians(lat2))
            * Math.Pow(Math.Sin(Radians(lon2 - lon1) / 2), 2);
        return 2 * 6371 * Math.Asin(Math.Sqrt(a));
    }

    private sealed record ChargePoint(
        string Id, string Name, double Latitude, double Longitude, int Connectors);
}

public enum StartOutcome
{
    Started,
    UnknownConnector,
    Busy,
    Reserved,
}

/// <summary>
/// One charge point as the driver prototype's Find a charger list reads it (Interlude E): the
/// same names and types as its ChargePointSummary.
/// </summary>
public sealed record ChargePointSummary(
    string Id,
    string Name,
    double Latitude,
    double Longitude,
    int AvailableConnectors,
    int Connectors);
