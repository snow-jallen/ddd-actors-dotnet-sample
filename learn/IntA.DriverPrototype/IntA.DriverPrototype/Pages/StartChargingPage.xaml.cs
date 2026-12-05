using System.Globalization;
using IntA.DriverPrototype.Core;

namespace IntA.DriverPrototype.Pages;

/// <summary>
/// <i>Start charging</i>: connector, spend cap and a start button. The prototype has no server,
/// so the button only checks the form and says what it would send.
/// </summary>
public sealed partial class StartChargingPage : ContentPage
{
    public StartChargingPage(ChargerSummary charger)
    {
        InitializeComponent();
        ChargerName.Text = charger.DisplayName;
        foreach (var connector in charger.Connectors.Where(c => c.IsAvailable))
            ConnectorPicker.Items.Add($"{connector.ConnectorId} ({connector.MaxPowerKw} kW)");
        ConnectorPicker.SelectedIndex = 0;
    }

    private async void OnStartClicked(object? sender, EventArgs e)
    {
        var error = SpendCap.Validate(
            SpendCapEntry.Text, CultureInfo.CurrentCulture, out var cap);
        SpendCapError.Text = error;
        SpendCapError.IsVisible = error is not null;
        if (error is not null)
        {
            // Sighted drivers see the red line; screen reader users hear it.
            SemanticScreenReader.Announce(error);
            return;
        }

        var connector = ConnectorPicker.SelectedItem;
        var message = $"Would start charging on {connector} with a cap of {cap:0.00} USD.";
        await DisplayAlertAsync("Prototype", message, "OK");
    }
}
