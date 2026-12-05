using IntC.DriverMvvm.Core.Charging;

namespace IntC.DriverMvvm.App.Pages;

/// <summary>
/// Start charging. Shell hands the navigation parameters to the page, which passes them on
/// to the view model: the core cannot see MAUI's <see cref="IQueryAttributable"/>.
/// </summary>
public sealed partial class StartChargingPage : ContentPage, IQueryAttributable
{
    private readonly StartChargingViewModel _viewModel;

    public StartChargingPage(StartChargingViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        _viewModel.ApplyParameters(query.AsReadOnly());
}
