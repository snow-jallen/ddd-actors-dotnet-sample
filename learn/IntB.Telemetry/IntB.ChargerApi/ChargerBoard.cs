namespace IntB.ChargerApi;

public enum ConnectorStatus
{
    Available,
    Occupied,
}

/// <summary>How the driver started: an RFID card at the charger, or the driver app.</summary>
public enum StartMethod
{
    Rfid,
    App,
}

public enum StartOutcome
{
    Started,
    UnknownConnector,
    Occupied,
}

public sealed record ConnectorView(string ConnectorId, ConnectorStatus Status);

public sealed record ChargerView(string ChargePointId, IReadOnlyList<ConnectorView> Connectors);

/// <summary>
/// The status of every connector this service knows, in memory. A lock makes each start a
/// single check-then-act (section 2.1); the book's later chapters give each charge point an
/// actor instead.
/// </summary>
public sealed class ChargerBoard(IEnumerable<(string ChargePointId, int Connectors)> chargers)
{
    private readonly Lock _gate = new();

    private readonly Dictionary<string, ConnectorStatus[]> _connectors = chargers.ToDictionary(
        charger => charger.ChargePointId,
        charger => new ConnectorStatus[charger.Connectors]);

    /// <summary>The bus depot's three charge points, two connectors each.</summary>
    public static ChargerBoard SlcDepot() =>
        new([("OHM-SLC-0041", 2), ("OHM-SLC-0042", 2), ("OHM-SLC-0043", 2)]);

    public int ChargePoints => _connectors.Count;

    public ChargerView? Find(string chargePointId)
    {
        lock (_gate)
        {
            if (!_connectors.TryGetValue(chargePointId, out var statuses))
                return null;

            var connectors = statuses
                .Select((status, index) => new ConnectorView(
                    ConnectorId(chargePointId, index + 1), status))
                .ToList();
            return new ChargerView(chargePointId, connectors);
        }
    }

    public StartOutcome TryStart(string chargePointId, int connector)
    {
        lock (_gate)
        {
            if (!_connectors.TryGetValue(chargePointId, out var statuses)
                || connector < 1 || connector > statuses.Length)
                return StartOutcome.UnknownConnector;

            if (statuses[connector - 1] == ConnectorStatus.Occupied)
                return StartOutcome.Occupied;

            statuses[connector - 1] = ConnectorStatus.Occupied;
            return StartOutcome.Started;
        }
    }

    /// <summary>A connector's id in Ohmline's language: <c>OHM-SLC-0042/1</c>.</summary>
    public static string ConnectorId(string chargePointId, int connector) =>
        $"{chargePointId}/{connector}";
}
