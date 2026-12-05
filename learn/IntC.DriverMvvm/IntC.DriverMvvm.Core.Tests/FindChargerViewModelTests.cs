using System.Collections.Specialized;
using IntC.DriverMvvm.Core.Chargers;
using IntC.DriverMvvm.Core.Navigation;

namespace IntC.DriverMvvm.Core.Tests;

public sealed class FindChargerViewModelTests
{
    private readonly RecordingNavigator _navigator = new();

    [Fact]
    public async Task Given_two_chargers_nearby_when_loaded_then_the_list_shows_both()
    {
        var screen = ScreenFor(new FakeChargingApi());
        var added = new List<NearbyCharger>();
        screen.Chargers.CollectionChanged += (_, e) =>
        {
            if (e.Action == NotifyCollectionChangedAction.Add)
            {
                added.AddRange(e.NewItems!.Cast<NearbyCharger>());
            }
        };

        await screen.LoadCommand.ExecuteAsync(null);

        screen.Chargers.ShouldBe([FakeChargingApi.Depot, FakeChargingApi.Library]);
        added.ShouldBe([FakeChargingApi.Depot, FakeChargingApi.Library]);
        screen.Message.ShouldBeNull();
    }

    [Fact]
    public async Task Given_a_loaded_list_when_only_available_is_set_then_full_chargers_go()
    {
        var screen = ScreenFor(new FakeChargingApi());
        await screen.LoadCommand.ExecuteAsync(null);
        var changed = new List<string?>();
        screen.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        screen.OnlyAvailable = true;

        changed.ShouldBe([nameof(FindChargerViewModel.OnlyAvailable)]);
        screen.Chargers.ShouldBe([FakeChargingApi.Depot]);
    }

    [Fact]
    public void Setting_a_property_to_the_value_it_has_raises_no_notification()
    {
        var screen = ScreenFor(new FakeChargingApi());
        var changed = new List<string?>();
        screen.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        screen.OnlyAvailable = false;

        changed.ShouldBeEmpty();
    }

    [Fact]
    public async Task Given_no_network_when_loaded_then_the_driver_is_told_in_the_apps_words()
    {
        var screen = ScreenFor(new FakeChargingApi { Unreachable = true });

        await screen.LoadCommand.ExecuteAsync(null);

        screen.Message.ShouldBe("Ohmline cannot be reached. Check your connection and try again.");
        screen.Chargers.ShouldBeEmpty();
    }

    [Fact]
    public void A_charger_with_no_free_connector_cannot_be_chosen()
    {
        var screen = ScreenFor(new FakeChargingApi());

        screen.ChooseCommand.CanExecute(FakeChargingApi.Library).ShouldBeFalse();
        screen.ChooseCommand.CanExecute(FakeChargingApi.Depot).ShouldBeTrue();
        screen.ChooseCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task Choosing_a_charger_navigates_to_start_charging_with_that_charger()
    {
        var screen = ScreenFor(new FakeChargingApi());

        await screen.ChooseCommand.ExecuteAsync(FakeChargingApi.Depot);

        var (route, parameters) = _navigator.Calls.ShouldHaveSingleItem();
        route.ShouldBe(Routes.StartCharging);
        parameters[Routes.Charger].ShouldBe(FakeChargingApi.Depot);
    }

    private FindChargerViewModel ScreenFor(FakeChargingApi api) => new(api, _navigator);
}
