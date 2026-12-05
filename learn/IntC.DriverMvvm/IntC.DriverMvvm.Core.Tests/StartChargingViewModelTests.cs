using IntC.DriverMvvm.Core.Charging;
using IntC.DriverMvvm.Core.Navigation;

namespace IntC.DriverMvvm.Core.Tests;

public sealed class StartChargingViewModelTests
{
    private readonly FakeChargingApi _api = new();

    [Fact]
    public void Given_the_chosen_charger_then_its_free_connectors_are_offered()
    {
        var screen = new StartChargingViewModel(_api);

        screen.ApplyParameters(new Dictionary<string, object>
        {
            [Routes.Charger] = FakeChargingApi.Depot,
        });

        screen.Charger.ShouldBe(FakeChargingApi.Depot);
        screen.Connectors.ShouldBe(["OHM-SLC-0042/1", "OHM-SLC-0042/2"]);
        screen.SelectedConnector.ShouldBe("OHM-SLC-0042/1");
    }

    [Fact]
    public void Before_a_charger_arrives_start_charging_cannot_execute()
    {
        var screen = new StartChargingViewModel(_api);

        screen.StartChargingCommand.CanExecute(null).ShouldBeFalse();
    }

    [Theory]
    [InlineData("40", true)]
    [InlineData("150", true)]
    [InlineData("4.99", false)]
    [InlineData("151", false)]
    [InlineData("forty", false)]
    [InlineData("", false)]
    public void The_spend_cap_decides_whether_start_charging_can_execute(string text, bool can)
    {
        var screen = ReadyScreen();

        screen.SpendCapText = text;

        screen.StartChargingCommand.CanExecute(null).ShouldBe(can);
    }

    [Fact]
    public void Changing_the_spend_cap_tells_the_button_to_ask_again()
    {
        var screen = ReadyScreen();
        var asked = 0;
        screen.StartChargingCommand.CanExecuteChanged += (_, _) => asked++;

        screen.SpendCapText = "forty";
        screen.SpendCapText = "45";

        asked.ShouldBe(2);
    }

    [Fact]
    public async Task While_a_start_is_in_flight_a_second_tap_cannot_start_another()
    {
        var screen = ReadyScreen();

        var first = screen.StartChargingCommand.ExecuteAsync(null);

        screen.StartChargingCommand.IsRunning.ShouldBeTrue();
        screen.StartChargingCommand.CanExecute(null).ShouldBeFalse();
        _api.StartAnswer.SetResult(true);
        await first;
        screen.StartChargingCommand.CanExecute(null).ShouldBeTrue();
        _api.StartRequests.ShouldBe([("OHM-SLC-0042/1", 40m)]);
        screen.Message.ShouldBe("Charging requested on OHM-SLC-0042/1, up to USD 40.00.");
    }

    private StartChargingViewModel ReadyScreen()
    {
        var screen = new StartChargingViewModel(_api);
        screen.ApplyParameters(new Dictionary<string, object>
        {
            [Routes.Charger] = FakeChargingApi.Depot,
        });
        return screen;
    }
}
