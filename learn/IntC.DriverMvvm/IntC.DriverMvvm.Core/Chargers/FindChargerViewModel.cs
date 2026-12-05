using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using IntC.DriverMvvm.Core.Navigation;

namespace IntC.DriverMvvm.Core.Chargers;

/// <summary>
/// The Find a charger screen: the charge points near the driver, optionally only those with
/// a free connector. Choosing one opens Start charging with that charge point.
/// </summary>
public sealed partial class FindChargerViewModel(IChargingApi api, INavigator navigator)
    : ObservableObject
{
    private IReadOnlyList<NearbyCharger> _nearby = [];

    /// <summary>What the list shows. The page binds to it once; only its contents change.</summary>
    public ObservableCollection<NearbyCharger> Chargers { get; } = [];

    /// <summary>Hide charge points whose connectors are all in use.</summary>
    [ObservableProperty]
    public partial bool OnlyAvailable { get; set; }

    /// <summary>A sentence for the driver when something went wrong; null otherwise.</summary>
    [ObservableProperty]
    public partial string? Message { get; set; }

    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Message = null;
        try
        {
            _nearby = await api.FindNearbyAsync(cancellationToken);
            Show();
        }
        catch (HttpRequestException)
        {
            Message = "Ohmline cannot be reached. Check your connection and try again.";
        }
    }

    [RelayCommand(CanExecute = nameof(CanChoose))]
    private Task ChooseAsync(NearbyCharger? charger) =>
        navigator.GoToAsync(
            Routes.StartCharging,
            new Dictionary<string, object> { [Routes.Charger] = charger! });

    private static bool CanChoose(NearbyCharger? charger) => charger is { IsAvailable: true };

    partial void OnOnlyAvailableChanged(bool value) => Show();

    /// <summary>Refills the list in place, so the page keeps its one collection.</summary>
    private void Show()
    {
        Chargers.Clear();
        foreach (var charger in _nearby.Where(c => c.IsAvailable || !OnlyAvailable))
        {
            Chargers.Add(charger);
        }
    }
}
