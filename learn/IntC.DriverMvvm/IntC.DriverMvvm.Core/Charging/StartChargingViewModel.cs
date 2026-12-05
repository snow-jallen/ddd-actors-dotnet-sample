using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntC.DriverMvvm.Core.Chargers;
using IntC.DriverMvvm.Core.Navigation;

namespace IntC.DriverMvvm.Core.Charging;

/// <summary>
/// The Start charging screen: the driver picks a free connector of the charge point chosen on
/// Find a charger, sets a spend cap, and taps Start charging.
/// </summary>
public sealed partial class StartChargingViewModel(IChargingApi api) : ObservableObject
{
    public const decimal LowestSpendCap = 5m;
    public const decimal HighestSpendCap = 150m;

    [ObservableProperty]
    public partial NearbyCharger? Charger { get; set; }

    /// <summary>The free connectors' ids, for the picker.</summary>
    public ObservableCollection<string> Connectors { get; } = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartChargingCommand))]
    public partial string? SelectedConnector { get; set; }

    /// <summary>What the driver typed, in USD; checked by <see cref="CanStartCharging"/>.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartChargingCommand))]
    public partial string SpendCapText { get; set; } = "40";

    [ObservableProperty]
    public partial string? Message { get; set; }

    /// <summary>
    /// Receives the navigation parameters, which the page passes on from Shell's
    /// <c>IQueryAttributable</c>: the charge point the driver chose, and nothing else.
    /// </summary>
    public void ApplyParameters(IReadOnlyDictionary<string, object> parameters)
    {
        if (!parameters.TryGetValue(Routes.Charger, out var value)
            || value is not NearbyCharger charger)
        {
            return;
        }

        Charger = charger;
        Message = null;
        Connectors.Clear();
        foreach (var connectorId in charger.AvailableConnectorIds)
        {
            Connectors.Add(connectorId);
        }

        SelectedConnector = Connectors.FirstOrDefault();
    }

    [RelayCommand(CanExecute = nameof(CanStartCharging))]
    private async Task StartChargingAsync(CancellationToken cancellationToken)
    {
        var connectorId = SelectedConnector!;
        var spendCap = ReadSpendCap()!.Value;
        try
        {
            var accepted = await api.StartChargingAsync(connectorId, spendCap, cancellationToken);
            Message = accepted
                ? $"Charging requested on {connectorId}, up to USD {spendCap:0.00}."
                : $"{connectorId} cannot start right now. Try another connector.";
        }
        catch (HttpRequestException)
        {
            Message = "Ohmline cannot be reached. Check your connection and try again.";
        }
    }

    private bool CanStartCharging() => SelectedConnector is not null && ReadSpendCap() is not null;

    /// <summary>The spend cap, if the text is an amount Ohmline accepts; null otherwise.</summary>
    private decimal? ReadSpendCap() =>
        decimal.TryParse(SpendCapText, NumberStyles.Number, CultureInfo.InvariantCulture,
            out var amount)
        && amount is >= LowestSpendCap and <= HighestSpendCap
            ? amount
            : null;
}
