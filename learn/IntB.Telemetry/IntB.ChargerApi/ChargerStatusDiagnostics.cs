using System.Diagnostics;

namespace IntB.ChargerApi;

/// <summary>
/// The service's names for its own telemetry. Durable: the service defaults listen for
/// "Ohmline.*", and dashboards filter by it.
/// </summary>
public static class ChargerStatusDiagnostics
{
    /// <summary>The name of the activity source and of the meter: one of each.</summary>
    public const string Name = "Ohmline.ChargerStatus";

    /// <summary>
    /// Static, like the BCL's own sources. <c>StartActivity</c> returns null until a listener,
    /// such as the OpenTelemetry SDK, asks for <see cref="Name"/>.
    /// </summary>
    public static ActivitySource ActivitySource { get; } = new(Name);
}
