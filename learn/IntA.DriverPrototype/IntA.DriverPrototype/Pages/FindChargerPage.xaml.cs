using IntA.DriverPrototype.Core;

namespace IntA.DriverPrototype.Pages;

/// <summary>
/// <i>Find a charger</i>, in plain code-behind: the page builds its own rows and handles its own
/// events. Interlude C moves this into a view model with bindings.
/// </summary>
public sealed partial class FindChargerPage : ContentPage
{
    public FindChargerPage()
    {
        InitializeComponent();
        ShowChargers();
    }

    private void OnOnlyFreeToggled(object? sender, ToggledEventArgs e) => ShowChargers();

    private void ShowChargers()
    {
        ChargerList.Children.Clear();
        foreach (var charger in NearbyChargers.Sample)
        {
            if (OnlyFree.IsToggled && charger.AvailableConnectors == 0)
                continue;
            var row = new ChargerRow(charger);
            row.ChargeRequested += async (_, chosen) =>
                await Navigation.PushAsync(new StartChargingPage(chosen));
            ChargerList.Children.Add(row);
        }
    }
}
