using IntC.DriverMvvm.Core.Navigation;

namespace IntC.DriverMvvm.Core.Tests;

/// <summary>Shell, as a test sees it: every navigation, in order, and nothing on screen.</summary>
internal sealed class RecordingNavigator : INavigator
{
    public List<(string Route, IReadOnlyDictionary<string, object> Parameters)> Calls { get; } = [];

    public Task GoToAsync(string route, IReadOnlyDictionary<string, object> parameters)
    {
        Calls.Add((route, parameters));
        return Task.CompletedTask;
    }
}
