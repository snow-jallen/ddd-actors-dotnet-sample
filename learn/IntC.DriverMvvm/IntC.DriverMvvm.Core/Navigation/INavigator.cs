namespace IntC.DriverMvvm.Core.Navigation;

/// <summary>
/// The port a view model navigates through. The head implements it with Shell; a test
/// implements it with a list that records every call.
/// </summary>
public interface INavigator
{
    Task GoToAsync(string route, IReadOnlyDictionary<string, object> parameters);
}
