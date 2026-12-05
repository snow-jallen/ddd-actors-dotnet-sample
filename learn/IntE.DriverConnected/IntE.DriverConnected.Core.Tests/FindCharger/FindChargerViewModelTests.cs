using System.Net;
using IntE.DriverConnected.Core.Api;
using IntE.DriverConnected.Core.Connectivity;
using IntE.DriverConnected.Core.FindCharger;
using IntE.DriverConnected.Core.Location;
using IntE.DriverConnected.Core.Storage;
using Microsoft.Extensions.Time.Testing;

namespace IntE.DriverConnected.Core.Tests.FindCharger;

/// <summary>The screen's view model with every port faked and a real SQLite file.</summary>
public sealed class FindChargerViewModelTests : IDisposable
{
    private const string TwoChargers = """
        [{"id":"OHM-SLC-0043","name":"Bus depot, fleet bays","latitude":40.7700,
          "longitude":-111.8910,"availableConnectors":0,"connectors":2},
         {"id":"OHM-SLC-0042","name":"Bus depot, public bays","latitude":40.7618,
          "longitude":-111.8910,"availableConnectors":1,"connectors":2}]
        """;

    private static readonly GeoPoint Depot = new(40.7608, -111.8910);

    private readonly TemporaryDatabase _file = new();
    private readonly FakeTimeProvider _clock =
        new(new DateTimeOffset(2027, 3, 15, 14, 5, 0, TimeSpan.Zero));
    private readonly FakeServer _server = new();
    private readonly FakeNetwork _network = new();
    private readonly FakeLocation _location = new();
    private readonly FakeCompass _compass = new();
    private readonly ChargePointStore _store;

    public FindChargerViewModelTests()
    {
        _store = new ChargePointStore(_file.ConnectionString);
        _location.LastKnown = new LocationFix(Depot, 20, _clock.GetUtcNow());
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Given_the_server_answers_then_the_list_is_nearest_first_and_saved()
    {
        _server.Answers(HttpStatusCode.OK, TwoChargers);
        using var screen = await OpenAsync();

        await screen.RefreshCommand.ExecuteAsync(null);

        screen.Chargers.Select(row => (row.Id, row.Distance)).ShouldBe(
            [("OHM-SLC-0042", "111 m"), ("OHM-SLC-0043", "1.0 km")]);
        screen.Connection.Value.ShouldBeOfType<Online>();
        screen.Banner.ShouldBeNull();
        (await _store.ReadNearbyAsync(Ct)).FetchedUtc.ShouldBe(_clock.GetUtcNow());
    }

    [Fact]
    public async Task Given_no_network_then_the_saved_list_shows_with_its_age_and_nothing_is_sent()
    {
        await SavedEarlierAsync();
        _network.HasInternet = false;
        using var screen = await OpenAsync();

        await screen.RefreshCommand.ExecuteAsync(null);

        screen.Chargers.Count.ShouldBe(2);
        screen.Banner.ShouldBe("You are offline. Availability as of 13:05 may have changed.");
        _server.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Given_a_network_but_no_answer_then_the_saved_list_shows_as_unreachable()
    {
        await SavedEarlierAsync();
        _server.IsUnreachable();
        using var screen = await OpenAsync();

        await screen.RefreshCommand.ExecuteAsync(null);

        screen.Chargers.Count.ShouldBe(2);
        screen.Connection.Value.ShouldBeOfType<ServerUnreachable>();
        screen.Banner.ShouldBe(
            "Ohmline cannot be reached right now. Availability as of 13:05 may have changed.");
    }

    [Fact]
    public async Task Given_offline_when_the_network_returns_then_the_list_is_fetched_again()
    {
        await SavedEarlierAsync();
        _network.HasInternet = false;
        using var screen = await OpenAsync();
        await screen.RefreshCommand.ExecuteAsync(null);
        _server.Answers(HttpStatusCode.OK, TwoChargers);

        _network.HasInternet = true;
        await screen.RefreshCommand.ExecutionTask!;

        _server.Requests.Count.ShouldBe(1);
        screen.Banner.ShouldBeNull();
    }

    [Fact]
    public async Task Given_location_not_allowed_then_the_screen_asks_and_loads_once_allowed()
    {
        _location.Granted = false;
        using var screen = await OpenAsync();
        await screen.RefreshCommand.ExecuteAsync(null);
        screen.NeedsLocation.ShouldBeTrue();
        _server.Requests.ShouldBeEmpty();
        _server.Answers(HttpStatusCode.OK, TwoChargers);

        await screen.AllowLocationCommand.ExecuteAsync(null);

        screen.NeedsLocation.ShouldBeFalse();
        screen.Chargers.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Given_listening_then_a_fix_100_m_away_does_not_reload_but_1_km_does()
    {
        _server.Answers(HttpStatusCode.OK, TwoChargers).Answers(HttpStatusCode.OK, TwoChargers);
        using var screen = await OpenAsync();
        await screen.AppearingAsync();

        _location.MoveTo(FixAt(Depot with { Latitude = 40.7617 })); // 100 m north
        _location.MoveTo(FixAt(Depot with { Latitude = 40.7698 })); // 1 km north
        await screen.RefreshCommand.ExecutionTask!;

        _server.Requests.Count.ShouldBe(2);
    }

    [Fact]
    public async Task Given_the_compass_then_the_nearest_charger_is_named_with_a_direction()
    {
        _server.Answers(HttpStatusCode.OK, TwoChargers);
        using var screen = await OpenAsync();
        await screen.AppearingAsync();

        _compass.Turn(270);

        screen.Pointer.ShouldBe("Bus depot, public bays is 111 m to your right.");
    }

    [Fact]
    public async Task Given_the_page_goes_away_then_the_compass_and_location_stop()
    {
        _server.Answers(HttpStatusCode.OK, TwoChargers);
        using var screen = await OpenAsync();
        await screen.AppearingAsync();
        (_compass.Running, _location.Listening).ShouldBe((true, true));

        screen.Disappearing();

        (_compass.Running, _location.Listening).ShouldBe((false, false));
    }

    public void Dispose() => _file.Dispose();

    private async Task<FindChargerViewModel> OpenAsync()
    {
        await _store.MigrateAsync(Ct);
        return new FindChargerViewModel(
            new DriverApiClient(_server.Client()), _store, _network, _location, _compass, _clock);
    }

    private LocationFix FixAt(GeoPoint point) => new(point, 20, _clock.GetUtcNow());

    private async Task SavedEarlierAsync()
    {
        await _store.MigrateAsync(Ct);
        await _store.ReplaceNearbyAsync(
            [
                new("OHM-SLC-0042", "Bus depot, public bays", 40.7618, -111.8910, 1, 2),
                new("OHM-SLC-0043", "Bus depot, fleet bays", 40.7700, -111.8910, 0, 2),
            ],
            _clock.GetUtcNow().AddHours(-1),
            Ct);
    }
}
