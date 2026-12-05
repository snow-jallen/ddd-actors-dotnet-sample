namespace IntF.Shipping.App;

public sealed class App : Application
{
    protected override Window CreateWindow(IActivationState? activationState) =>
        new(new VersionPage());
}
