using System.Globalization;
using IntC.DriverMvvm.Core.Chargers;

namespace IntC.DriverMvvm.App.Before;

/// <summary>
/// Start charging as a code-behind page, the way the prototype began: the rules, the state
/// and the controls in one class that only a running app can create.
/// </summary>
public sealed partial class CodeBehindPage : ContentPage
{
    private readonly IChargingApi _api;

    public CodeBehindPage(IChargingApi api)
    {
        InitializeComponent();
        _api = api;
    }

    private async void OnStartClicked(object? sender, EventArgs e)
    {
        var connectorId = ConnectorEntry.Text?.Trim() ?? "";
        if (!decimal.TryParse(SpendCapEntry.Text, NumberStyles.Number,
                CultureInfo.InvariantCulture, out var spendCap)
            || spendCap is < 5m or > 150m)
        {
            MessageLabel.Text = "Enter a spend cap from 5 to 150 USD.";
            return;
        }

        StartButton.IsEnabled = false;
        try
        {
            var accepted = await _api.StartChargingAsync(connectorId, spendCap, default);
            MessageLabel.Text = accepted
                ? $"Charging requested on {connectorId}, up to USD {spendCap:0.00}."
                : $"{connectorId} cannot start right now. Try another connector.";
        }
        catch (HttpRequestException)
        {
            MessageLabel.Text = "Ohmline cannot be reached. Check your connection and try again.";
        }
        finally
        {
            StartButton.IsEnabled = true;
        }
    }
}
