using IntA.DriverPrototype.Core;

namespace IntA.DriverPrototype.Pages;

public sealed partial class ChargerRow : ContentView
{
    private readonly ChargerSummary _charger;

    public ChargerRow(ChargerSummary charger)
    {
        InitializeComponent();
        _charger = charger;
        NameLabel.Text = charger.DisplayName;
        DistanceLabel.Text = $"{charger.DistanceKm:0.0} km";
        AvailabilityLabel.Text = charger.AvailabilityText;
        PriceLabel.Text = $"{charger.PricePerKwh:0.00} USD/kWh";
        ChargeButton.IsEnabled = charger.AvailableConnectors > 0;
        // Three buttons that all say "Charge here" sound identical to a screen reader.
        SemanticProperties.SetDescription(ChargeButton, $"Charge at {charger.DisplayName}");
    }

    public event EventHandler<ChargerSummary>? ChargeRequested;

    private void OnChargeClicked(object? sender, EventArgs e) =>
        ChargeRequested?.Invoke(this, _charger);
}
