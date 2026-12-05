namespace IntE.DriverConnected.Core.Location;

/// <summary>
/// The phone's heading, from the head's adapter over MAUI's <c>Compass</c> (section E.5). It
/// turns "the charger is north-east of you" into "the charger is ahead and to your right".
/// </summary>
public interface ICompass
{
    bool IsSupported { get; }

    void Start();

    void Stop();

    /// <summary>Degrees from magnetic north, on the UI thread.</summary>
    event EventHandler<double>? HeadingChanged;
}

/// <summary>Bearings as words a driver walking across a car park can use.</summary>
public static class Direction
{
    public static string Relative(double bearingToTarget, double heading)
    {
        var turn = (bearingToTarget - heading + 360) % 360;
        return turn switch
        {
            < 45 or >= 315 => "ahead",
            < 135 => "to your right",
            < 225 => "behind you",
            _ => "to your left",
        };
    }
}
