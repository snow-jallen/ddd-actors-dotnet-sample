using IntC.DriverMvvm.Core.Navigation;

namespace IntC.DriverMvvm.App.Platform;

/// <summary>
/// The core's <see cref="INavigator"/>, as Shell navigation. The parameters are single use:
/// Shell clears them after the navigation, so going back to a page does not apply them again.
/// </summary>
public sealed class ShellNavigator : INavigator
{
    public Task GoToAsync(string route, IReadOnlyDictionary<string, object> parameters) =>
        Shell.Current.GoToAsync(route, new ShellNavigationQueryParameters(parameters));
}
