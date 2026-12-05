using IntE.DriverConnected.Core.FindCharger;

namespace IntE.DriverConnected.App;

public sealed partial class FindChargerPage : ContentPage
{
    private readonly FindChargerViewModel _screen;

    public FindChargerPage(FindChargerViewModel screen)
    {
        InitializeComponent();
        BindingContext = _screen = screen;
    }

    // The compass and location run only while the page is on screen (sections E.5 and E.6).
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _screen.AppearingAsync();
    }

    protected override void OnDisappearing()
    {
        _screen.Disappearing();
        base.OnDisappearing();
    }
}
