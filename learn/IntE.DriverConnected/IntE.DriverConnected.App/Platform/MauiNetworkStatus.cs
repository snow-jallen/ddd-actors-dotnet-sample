using IntE.DriverConnected.Core.Connectivity;

namespace IntE.DriverConnected.App.Platform;

/// <summary>
/// The core's <see cref="INetworkStatus"/> from MAUI's <see cref="Connectivity"/> (section E.3).
/// Android needs the <c>ACCESS_NETWORK_STATE</c> permission for it.
/// </summary>
public sealed class MauiNetworkStatus : INetworkStatus
{
    private readonly IConnectivity _connectivity = Connectivity.Current;

    public MauiNetworkStatus() =>
        _connectivity.ConnectivityChanged += (_, _) =>
            MainThread.BeginInvokeOnMainThread(() => Changed?.Invoke(this, EventArgs.Empty));

    // A captive portal reports ConstrainedInternet. Worth a request: only a request can tell.
    public bool HasInternet => _connectivity.NetworkAccess
        is NetworkAccess.Internet or NetworkAccess.ConstrainedInternet;

    public event EventHandler? Changed;
}
