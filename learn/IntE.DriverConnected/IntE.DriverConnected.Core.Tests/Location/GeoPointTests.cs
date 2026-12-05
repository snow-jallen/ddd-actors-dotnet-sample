using IntE.DriverConnected.Core.Location;

namespace IntE.DriverConnected.Core.Tests.Location;

public sealed class GeoPointTests
{
    private static readonly GeoPoint Depot = new(40.7608, -111.8910);

    [Fact]
    public void Given_a_point_a_hundredth_of_a_degree_north_then_it_is_1112_m_away_due_north()
    {
        var north = Depot with { Latitude = Depot.Latitude + 0.01 };

        Depot.MetresTo(north).ShouldBe(1112, tolerance: 1);
        Depot.BearingTo(north).ShouldBe(0, tolerance: 0.001);
    }

    [Fact]
    public void Given_a_point_due_east_then_the_bearing_is_90_degrees()
    {
        Depot.BearingTo(Depot with { Longitude = Depot.Longitude + 0.01 })
            .ShouldBe(90, tolerance: 0.01);
    }

    [Theory]
    [InlineData(45, 40, "ahead")]
    [InlineData(45, 300, "to your right")]
    [InlineData(200, 0, "behind you")]
    [InlineData(10, 100, "to your left")]
    public void Given_a_bearing_and_a_heading_then_the_direction_is_in_words(
        double bearing, double heading, string expected)
    {
        Direction.Relative(bearing, heading).ShouldBe(expected);
    }
}
