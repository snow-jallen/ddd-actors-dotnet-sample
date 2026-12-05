using IntC.DriverMvvm.Core.Chargers;

namespace IntC.DriverMvvm.App.Pages;

/// <summary>Find a charger: the view model does the work; the page only starts it.</summary>
public sealed partial class FindChargerPage : ContentPage
{
    private readonly FindChargerViewModel _viewModel;

    public FindChargerPage(FindChargerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (_viewModel.Chargers.Count == 0)
        {
            _viewModel.LoadCommand.Execute(null);
        }
    }
}
