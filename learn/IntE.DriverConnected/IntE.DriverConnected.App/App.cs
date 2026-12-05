namespace IntE.DriverConnected.App;

/// <summary>The prototype's one window, showing the Find a charger page.</summary>
public sealed class App(IServiceProvider services) : Application
{
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new NavigationPage(services.GetRequiredService<FindChargerPage>()));
}
