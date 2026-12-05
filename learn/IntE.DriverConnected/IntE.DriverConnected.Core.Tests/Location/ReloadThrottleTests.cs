using IntE.DriverConnected.Core.Location;
using Microsoft.Extensions.Time.Testing;

namespace IntE.DriverConnected.Core.Tests.Location;

public sealed class ReloadThrottleTests
{
    private static readonly GeoPoint Depot = new(40.7608, -111.8910);

    private readonly FakeTimeProvider _clock = new();

    [Fact]
    public void Given_a_fix_200_m_away_a_minute_later_then_no_reload()
    {
        var throttle = new ReloadThrottle(_clock);
        throttle.Reloaded(Depot);
        _clock.Advance(TimeSpan.FromMinutes(1));

        throttle.ShouldReload(Depot with { Latitude = Depot.Latitude + 0.0018 }).ShouldBeFalse();
    }

    [Fact]
    public void Given_a_fix_more_than_500_m_away_then_reload()
    {
        var throttle = new ReloadThrottle(_clock);
        throttle.Reloaded(Depot);

        throttle.ShouldReload(Depot with { Latitude = Depot.Latitude + 0.005 }).ShouldBeTrue();
    }

    [Fact]
    public void Given_the_same_place_five_minutes_later_then_reload()
    {
        var throttle = new ReloadThrottle(_clock);
        throttle.Reloaded(Depot);
        _clock.Advance(TimeSpan.FromMinutes(5));

        throttle.ShouldReload(Depot).ShouldBeTrue();
    }
}
