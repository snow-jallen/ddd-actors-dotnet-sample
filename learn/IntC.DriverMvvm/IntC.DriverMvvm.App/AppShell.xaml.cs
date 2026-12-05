using IntC.DriverMvvm.App.Pages;
using IntC.DriverMvvm.Core.Navigation;

namespace IntC.DriverMvvm.App;

public sealed partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        // A detail page: pushed on top of Find a charger, never shown on its own.
        Routing.RegisterRoute(Routes.StartCharging, typeof(StartChargingPage));
    }
}
