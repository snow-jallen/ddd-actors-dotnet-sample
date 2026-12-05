using IntC.DriverMvvm.App.Pages;
using IntC.DriverMvvm.App.Platform;
using IntC.DriverMvvm.Core.Chargers;
using IntC.DriverMvvm.Core.Charging;
using IntC.DriverMvvm.Core.Navigation;
using Microsoft.Extensions.Logging;

namespace IntC.DriverMvvm.App;

/// <summary>
/// The composition root: the core's view models, the two adapters behind its ports, and the
/// pages. Shell resolves a routed page from this container, constructor arguments and all.
/// </summary>
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        builder.Services.AddSingleton<IChargingApi, PrototypeChargingApi>();
        builder.Services.AddSingleton<INavigator, ShellNavigator>();

        builder.Services.AddTransient<FindChargerViewModel>();
        builder.Services.AddTransient<FindChargerPage>();
        builder.Services.AddTransient<StartChargingViewModel>();
        builder.Services.AddTransient<StartChargingPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
