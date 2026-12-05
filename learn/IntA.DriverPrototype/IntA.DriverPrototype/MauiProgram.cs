using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;

namespace IntA.DriverPrototype;

/// <summary>
/// The composition root, as the template made it, plus a logger that reaches logcat. Every head
/// (Android, iOS, Mac Catalyst, Windows) calls <see cref="CreateMauiApp"/> from its own
/// entry point under <c>Platforms/</c>.
/// </summary>
public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        // The debugger's output window, when one is attached.
        builder.Logging.AddDebug();
#endif
        // Standard output, which .NET for Android writes to logcat: one plain line per entry.
        builder.Logging.AddSimpleConsole(console =>
        {
            console.SingleLine = true;
            console.ColorBehavior = LoggerColorBehavior.Disabled;
        });

        return builder.Build();
    }
}
