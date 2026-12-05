using IntA.DriverPrototype.Core;

namespace IntA.DriverPrototype.Tests;

public sealed class ChargerSummaryTests
{
    [Fact]
    public void Availability_is_said_in_words() =>
        NearbyChargers.Sample.Select(c => c.AvailabilityText).ShouldBe(
        [
            "1 of 2 connectors free",
            "2 of 2 connectors free",
            "No connector free",
        ]);

    [Fact]
    public void Connector_ids_belong_to_their_charge_point() =>
        NearbyChargers.Sample.ShouldAllBe(charger =>
            charger.Connectors.All(c => c.ConnectorId.StartsWith(charger.ChargePointId + "/")));
}
