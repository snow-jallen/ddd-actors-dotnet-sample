using IntE.DriverConnected.Core.Location;
using Microsoft.Extensions.Time.Testing;

namespace IntE.DriverConnected.Core.Tests.Location;

/// <summary>Last known first, fresh only when it must (section E.6).</summary>
public sealed class NearbyLocatorTests
{
    private static readonly GeoPoint Depot = new(40.7608, -111.8910);

    private readonly FakeTimeProvider _clock =
        new(new DateTimeOffset(2027, 3, 15, 14, 0, 0, TimeSpan.Zero));
    private readonly FakeLocation _location = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Given_a_recent_accurate_last_known_fix_then_no_fresh_fix_is_asked_for()
    {
        _location.LastKnown = new LocationFix(Depot, 30, _clock.GetUtcNow().AddSeconds(-40));

        var where = await new NearbyLocator(_location, _clock).LocateAsync(Ct);

        where.Value.ShouldBe(_location.LastKnown.Value);
        _location.FreshRequests.ShouldBe(0);
    }

    [Fact]
    public async Task Given_a_last_known_fix_ten_minutes_old_then_a_fresh_fix_is_used()
    {
        _location.LastKnown = new LocationFix(Depot, 30, _clock.GetUtcNow().AddMinutes(-10));
        _location.Fresh = new LocationFix(Depot, 12, _clock.GetUtcNow());

        var where = await new NearbyLocator(_location, _clock).LocateAsync(Ct);

        where.Value.ShouldBe(_location.Fresh.Value);
        _location.FreshRequests.ShouldBe(1);
    }

    [Fact]
    public async Task Given_an_old_fix_and_no_fresh_one_then_the_old_fix_still_sorts_the_list()
    {
        _location.LastKnown = new LocationFix(Depot, 900, _clock.GetUtcNow().AddHours(-3));

        var where = await new NearbyLocator(_location, _clock).LocateAsync(Ct);

        where.Value.ShouldBe(_location.LastKnown.Value);
    }

    [Fact]
    public async Task Given_no_permission_then_no_fresh_fix_is_asked_for()
    {
        _location.Granted = false;

        var where = await new NearbyLocator(_location, _clock).LocateAsync(Ct);

        where.Value.ShouldBeOfType<NoPermission>();
        _location.FreshRequests.ShouldBe(0);
    }
}
