namespace IntE.DriverConnected.Core.Location;

/// <summary>
/// Keeps location updates from becoming requests (section E.6). While the screen listens, the
/// platform may report a new fix every half minute; the list is reloaded only when the driver
/// has moved far enough, or the list is old enough, to change what the screen should show.
/// </summary>
public sealed class ReloadThrottle(TimeProvider clock)
{
    public const double MoveMetres = 500;

    public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(5);

    private (GeoPoint Where, DateTimeOffset When)? _lastReload;

    public bool ShouldReload(GeoPoint here) =>
        _lastReload is not { } last
        || here.MetresTo(last.Where) >= MoveMetres
        || clock.GetUtcNow() - last.When >= MaxAge;

    public void Reloaded(GeoPoint here) => _lastReload = (here, clock.GetUtcNow());
}
