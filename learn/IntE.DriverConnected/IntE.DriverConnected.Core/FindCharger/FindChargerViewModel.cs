using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntE.DriverConnected.Core.Api;
using IntE.DriverConnected.Core.Connectivity;
using IntE.DriverConnected.Core.Location;
using IntE.DriverConnected.Core.Storage;

namespace IntE.DriverConnected.Core.FindCharger;

/// <summary>
/// The Find a charger screen: nearby charge points from the server when it answers, from the
/// phone's own file when it does not, with a banner that says which (sections E.2 to E.6).
/// Transient, like the typed client it holds: a new one for each time the page is created.
/// </summary>
public sealed partial class FindChargerViewModel : ObservableObject, IDisposable
{
    public const double RadiusKm = 5;

    /// <summary>While the screen is open: a fix at most every 30 s, and only after 100 m.</summary>
    public static readonly TimeSpan ListenEvery = TimeSpan.FromSeconds(30);

    public const double ListenMetres = 100;

    private readonly DriverApiClient _api;
    private readonly ChargePointStore _store;
    private readonly INetworkStatus _network;
    private readonly NearbyLocator _locator;
    private readonly ILocationSource _location;
    private readonly ICompass _compass;
    private readonly ReloadThrottle _throttle;
    private readonly TimeProvider _clock;
    private GeoPoint? _here;
    private DateTimeOffset? _shownAsOf;

    public FindChargerViewModel(
        DriverApiClient api,
        ChargePointStore store,
        INetworkStatus network,
        ILocationSource location,
        ICompass compass,
        TimeProvider clock)
    {
        (_api, _store, _network, _location, _compass, _clock) =
            (api, store, network, location, compass, clock);
        _locator = new NearbyLocator(location, clock);
        _throttle = new ReloadThrottle(clock);
        _network.Changed += OnNetworkChanged;
        _location.Moved += OnMoved;
        _compass.HeadingChanged += OnHeadingChanged;
    }

    [ObservableProperty]
    public partial IReadOnlyList<NearbyCharger> Chargers { get; set; } = [];

    [ObservableProperty]
    public partial ConnectionState Connection { get; set; } = new Online();

    /// <summary>One sentence above the list, or none when the list is current.</summary>
    [ObservableProperty]
    public partial string? Banner { get; set; }

    /// <summary>Shows the "Use my location" button.</summary>
    [ObservableProperty]
    public partial bool NeedsLocation { get; set; }

    /// <summary>"OHM-SLC-0042 is 120 m to your left.", from the compass.</summary>
    [ObservableProperty]
    public partial string? Pointer { get; set; }

    [ObservableProperty]
    public partial bool IsRefreshing { get; set; }

    /// <summary>The page appeared: listen to the compass and to location, then load.</summary>
    public async Task AppearingAsync()
    {
        if (_compass.IsSupported)
        {
            _compass.Start();
        }

        await _location.StartListeningAsync(ListenEvery, ListenMetres);
        await RefreshCommand.ExecuteAsync(null);
    }

    /// <summary>The page went away: no sensor runs for a screen nobody sees.</summary>
    public void Disappearing()
    {
        _compass.Stop();
        _location.StopListening();
    }

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        IsRefreshing = true;
        try
        {
            var where = await _locator.LocateAsync(cancellationToken);
            NeedsLocation = where.Value is NoPermission;
            _here = where.Value is LocationFix fix ? fix.Point : _here;

            if (!_network.HasInternet)
            {
                await ShowCachedAsync(new NoNetwork(), cancellationToken);
            }
            else if (_here is not { } here)
            {
                await ShowCachedAsync(Connection, cancellationToken);
                Banner = "Allow location, or turn it on, to find chargers near you.";
            }
            else
            {
                await LoadAsync(here, cancellationToken);
            }
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task LoadAsync(GeoPoint here, CancellationToken cancellationToken)
    {
        _throttle.Reloaded(here);
        var answer = await _api.GetNearbyAsync(here, RadiusKm, cancellationToken);
        switch (answer.Value)
        {
            case Ok<List<ChargePointSummary>> ok:
                var now = _clock.GetUtcNow();
                await _store.ReplaceNearbyAsync(ok.Value, now, cancellationToken);
                await ShowAsync(ok.Value, now, new Online(), cancellationToken);
                break;
            case Unreachable unreachable:
                await ShowCachedAsync(new ServerUnreachable(unreachable.Reason), cancellationToken);
                break;
            default:
                Banner = ApiText.For(answer);
                break;
        }
    }

    [RelayCommand]
    private async Task AllowLocationAsync(CancellationToken cancellationToken)
    {
        if (await _location.RequestPermissionAsync())
        {
            await _location.StartListeningAsync(ListenEvery, ListenMetres);
            await RefreshAsync(cancellationToken);
        }
    }

    [RelayCommand]
    private async Task ToggleFavouriteAsync(
        NearbyCharger charger, CancellationToken cancellationToken)
    {
        if (charger.IsFavourite)
        {
            await _store.RemoveFavouriteAsync(charger.Id, cancellationToken);
        }
        else
        {
            await _store.AddFavouriteAsync(charger.Id, _clock.GetUtcNow(), cancellationToken);
        }

        await ShowCachedAsync(Connection, cancellationToken);
    }

    private async Task ShowCachedAsync(ConnectionState state, CancellationToken cancellationToken)
    {
        var cached = await _store.ReadNearbyAsync(cancellationToken);
        await ShowAsync(cached.Chargers, cached.FetchedUtc, state, cancellationToken);
    }

    private async Task ShowAsync(
        IReadOnlyList<ChargePointSummary> chargers,
        DateTimeOffset? asOf,
        ConnectionState state,
        CancellationToken cancellationToken)
    {
        var favourites = await _store.ReadFavouritesAsync(cancellationToken);
        Chargers = [.. chargers
            .Select(charger => NearbyCharger.From(charger, _here, favourites))
            .OrderBy(row => row.Metres ?? double.MaxValue)
            .ThenBy(row => row.Name)];
        _shownAsOf = asOf is { } at ? TimeZoneInfo.ConvertTime(at, _clock.LocalTimeZone) : null;
        Connection = state;
        Banner = ConnectionText.For(state, _shownAsOf);
    }

    private void OnNetworkChanged(object? sender, EventArgs e)
    {
        if (!_network.HasInternet)
        {
            Connection = new NoNetwork();
            Banner = ConnectionText.For(Connection, _shownAsOf);
        }
        else if (Connection.Value is not Online && RefreshCommand.CanExecute(null))
        {
            // A network came back: the only way to learn whether Ohmline is reachable is to ask.
            RefreshCommand.Execute(null);
        }
    }

    private void OnMoved(object? sender, LocationFix fix)
    {
        _here = fix.Point;
        if (_throttle.ShouldReload(fix.Point) && RefreshCommand.CanExecute(null))
        {
            RefreshCommand.Execute(null);
        }
    }

    private void OnHeadingChanged(object? sender, double heading)
    {
        // The setter raises PropertyChanged only when the sentence changes, not on every reading.
        Pointer = Chargers.FirstOrDefault() is { Bearing: { } bearing } nearest
            ? $"{nearest.Name} is {nearest.Distance} {Direction.Relative(bearing, heading)}."
            : null;
    }

    public void Dispose()
    {
        _network.Changed -= OnNetworkChanged;
        _location.Moved -= OnMoved;
        _compass.HeadingChanged -= OnHeadingChanged;
    }
}
