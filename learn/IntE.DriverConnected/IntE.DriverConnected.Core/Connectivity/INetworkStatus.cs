namespace IntE.DriverConnected.Core.Connectivity;

/// <summary>
/// The phone's own opinion of its network (section E.3). It saves a request that cannot work
/// and wakes the app when a network returns. It is a hint, never proof that Ohmline's server
/// can be reached: only a request can tell.
/// </summary>
public interface INetworkStatus
{
    /// <summary>The phone reports a network that may reach the internet.</summary>
    bool HasInternet { get; }

    /// <summary>Raised on the UI thread when the network changes.</summary>
    event EventHandler? Changed;
}
