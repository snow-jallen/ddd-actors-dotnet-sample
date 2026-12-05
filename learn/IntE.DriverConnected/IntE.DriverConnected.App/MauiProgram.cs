using IntE.DriverConnected.App.Platform;
using IntE.DriverConnected.Core.Api;
using IntE.DriverConnected.Core.Connectivity;
using IntE.DriverConnected.Core.FindCharger;
using IntE.DriverConnected.Core.Location;
using IntE.DriverConnected.Core.Storage;
// MAUI's global usings bring a Microsoft.Maui.Devices.Sensors.ICompass; the port is the core's.
using ICompass = IntE.DriverConnected.Core.Location.ICompass;

namespace IntE.DriverConnected.App;

/// <summary>The prototype's composition root: everything with logic comes from the core.</summary>
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();

        // Debug: the server on the development machine, which the emulator reaches as 10.0.2.2.
        // Release: the service you deployed in Interlude D, over HTTPS only (section E.1).
#if DEBUG
        var server = new Uri("http://10.0.2.2:5180/");
#else
        var server = new Uri("https://chargers.example.com/");
#endif
        builder.Services.AddDriverApi(server);

        // The phone's own file, in the app's private data folder (section E.4). SQLite has no
        // asynchronous I/O, so this migration runs synchronously either way.
        var file = Path.Combine(FileSystem.AppDataDirectory, "driver-prototype.db3");
        var store = new ChargePointStore($"Data Source={file}");
        store.MigrateAsync(CancellationToken.None).GetAwaiter().GetResult();
        builder.Services.AddSingleton(store);

        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<INetworkStatus, MauiNetworkStatus>();
        builder.Services.AddSingleton<ILocationSource, MauiLocationSource>();
        builder.Services.AddSingleton<ICompass, MauiCompass>();

        // Transient, like the typed client inside it (section E.1).
        builder.Services.AddTransient<FindChargerViewModel>();
        builder.Services.AddTransient<FindChargerPage>();

        return builder.Build();
    }
}
