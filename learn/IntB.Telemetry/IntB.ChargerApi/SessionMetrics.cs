using System.Diagnostics.Metrics;

namespace IntB.ChargerApi;

/// <summary>The service's instruments, on a meter that the host's factory makes and owns.</summary>
public sealed class SessionMetrics
{
    public const string SessionsStarted = "ohmline.sessions.started";

    /// <summary>A tag with two values the code names, never an id.</summary>
    public const string StartMethodTag = "start.method";

    private readonly Counter<long> _sessionsStarted;

    public SessionMetrics(IMeterFactory meters)
    {
        var meter = meters.Create(ChargerStatusDiagnostics.Name);
        _sessionsStarted = meter.CreateCounter<long>(
            SessionsStarted, unit: "{session}", description: "Charging sessions started");
    }

    public void SessionStarted(StartMethod startedBy) =>
        _sessionsStarted.Add(1, new KeyValuePair<string, object?>(
            StartMethodTag, TagValue(startedBy)));

    private static string TagValue(StartMethod startedBy) => startedBy switch
    {
        StartMethod.Rfid => "rfid",
        StartMethod.App => "app",
        _ => throw new ArgumentOutOfRangeException(nameof(startedBy), startedBy, null),
    };
}
