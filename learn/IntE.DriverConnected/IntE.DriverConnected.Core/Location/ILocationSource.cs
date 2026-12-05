namespace IntE.DriverConnected.Core.Location;

/// <summary>
/// Where the phone is, as the head's adapter over MAUI's <c>Geolocation</c> answers. No method
/// shows a permission prompt except <see cref="RequestPermissionAsync"/> (section E.5).
/// </summary>
public interface ILocationSource
{
    /// <summary>The fix the platform already holds, if any. Wakes no radio (section E.6).</summary>
    Task<LocationAnswer> LastKnownAsync(CancellationToken cancellationToken);

    /// <summary>A new fix at medium accuracy, waiting at most <paramref name="timeout"/>.</summary>
    Task<LocationAnswer> FreshAsync(TimeSpan timeout, CancellationToken cancellationToken);

    /// <summary>Asks the driver, if the platform still allows asking. True when granted.</summary>
    Task<bool> RequestPermissionAsync();

    /// <summary>
    /// Fixes while the app is in the foreground, no more often than <paramref name="minimumTime"/>
    /// and <paramref name="minimumMetres"/> allow. False without permission.
    /// </summary>
    Task<bool> StartListeningAsync(TimeSpan minimumTime, double minimumMetres);

    void StopListening();

    /// <summary>Raised on the UI thread with each fix while listening.</summary>
    event EventHandler<LocationFix>? Moved;
}

/// <summary>What asking for a location came to.</summary>
public union LocationAnswer(LocationFix, NoPermission, NoFix);

/// <summary>A position, how far off it may be, and when the platform measured it.</summary>
public sealed record LocationFix(GeoPoint Point, double? AccuracyMetres, DateTimeOffset Timestamp);

/// <summary>The driver has not allowed location, or has refused it.</summary>
public sealed record NoPermission;

/// <summary>Allowed, but no fix: location is off, or none arrived in time.</summary>
public sealed record NoFix(string Reason);
