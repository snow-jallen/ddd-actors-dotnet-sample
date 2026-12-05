using Microsoft.Extensions.Logging;

namespace IntA.DriverPrototype;

/// <summary>
/// The app and its one window. Every lifecycle event of the window becomes one structured log
/// entry, so you can watch Android drive the app from the outside (section A.3).
/// </summary>
public sealed partial class App : Application
{
    private readonly ILogger<App> _logger;

    public App(ILogger<App> logger)
    {
        InitializeComponent();
        _logger = logger;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell());
        window.Created += (_, _) => LogLifecycle(nameof(Window.Created));
        window.Activated += (_, _) => LogLifecycle(nameof(Window.Activated));
        window.Deactivated += (_, _) => LogLifecycle(nameof(Window.Deactivated));
        window.Stopped += (_, _) => LogLifecycle(nameof(Window.Stopped));
        window.Resumed += (_, _) => LogLifecycle(nameof(Window.Resumed));
        window.Destroying += (_, _) => LogLifecycle(nameof(Window.Destroying));
        return window;
    }

    // A message template, not an interpolated string: LifecycleEvent stays a named field that a
    // log backend can filter on (Interlude B).
    private void LogLifecycle(string lifecycleEvent) =>
        _logger.LogInformation("Window lifecycle {LifecycleEvent}", lifecycleEvent);
}
