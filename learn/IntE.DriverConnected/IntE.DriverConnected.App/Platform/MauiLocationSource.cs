using IntE.DriverConnected.Core.Location;
using MauiLocation = Microsoft.Maui.Devices.Sensors.Location;

namespace IntE.DriverConnected.App.Platform;

/// <summary>
/// The core's <see cref="ILocationSource"/> from MAUI's <see cref="Geolocation"/> and
/// <see cref="Permissions"/> (sections E.5 and E.6). Every method checks the permission first,
/// because the geolocation calls would otherwise show the prompt themselves, at a moment the
/// driver did not choose.
/// </summary>
public sealed class MauiLocationSource : ILocationSource
{
    private readonly IGeolocation _geolocation = Geolocation.Default;

    public MauiLocationSource() =>
        _geolocation.LocationChanged += (_, changed) => MainThread.BeginInvokeOnMainThread(
            () => Moved?.Invoke(this, Fix(changed.Location)));

    public event EventHandler<LocationFix>? Moved;

    public async Task<LocationAnswer> LastKnownAsync(CancellationToken cancellationToken)
    {
        if (!await IsGrantedAsync())
        {
            return new NoPermission();
        }

        return await AskAsync(
            () => _geolocation.GetLastKnownLocationAsync(), "no last known location");
    }

    public async Task<LocationAnswer> FreshAsync(
        TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (!await IsGrantedAsync())
        {
            return new NoPermission();
        }

        // Medium: 100 to 500 m on Android, enough to sort chargers, and cheaper than Best.
        var request = new GeolocationRequest(GeolocationAccuracy.Medium, timeout);
        return await AskAsync(
            () => _geolocation.GetLocationAsync(request, cancellationToken), "no fix in time");
    }

    public async Task<bool> RequestPermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted)
        {
            // Shows Android's dialog, unless the driver refused before and Android no longer
            // asks; then the answer is Denied at once, and only Settings can change it.
            status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        }

        return status == PermissionStatus.Granted;
    }

    public async Task<bool> StartListeningAsync(TimeSpan minimumTime, double minimumMetres)
    {
        if (_geolocation.IsListeningForeground || !await IsGrantedAsync())
        {
            return _geolocation.IsListeningForeground;
        }

        var request = new GeolocationListeningRequest(GeolocationAccuracy.Medium, minimumTime)
        {
            MinimumDistance = minimumMetres, // New in .NET MAUI 11.
        };
        return await _geolocation.StartListeningForegroundAsync(request);
    }

    public void StopListening() => _geolocation.StopListeningForeground();

    private static async Task<bool> IsGrantedAsync() =>
        await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>()
            == PermissionStatus.Granted;

    private static async Task<LocationAnswer> AskAsync(
        Func<Task<MauiLocation?>> ask, string noneReason)
    {
        try
        {
            return await ask() is { } location ? Fix(location) : new NoFix(noneReason);
        }
        catch (FeatureNotEnabledException)
        {
            return new NoFix("location is turned off");
        }
        catch (FeatureNotSupportedException)
        {
            return new NoFix("this device has no location");
        }
    }

    private static LocationFix Fix(MauiLocation location) => new(
        new GeoPoint(location.Latitude, location.Longitude),
        location.Accuracy,
        location.Timestamp);
}
