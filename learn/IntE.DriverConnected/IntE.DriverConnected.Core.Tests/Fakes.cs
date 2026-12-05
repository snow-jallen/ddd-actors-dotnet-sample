using IntE.DriverConnected.Core.Connectivity;
using IntE.DriverConnected.Core.Location;

namespace IntE.DriverConnected.Core.Tests;

/// <summary>The phone's network as a test sets it; changing it raises the event.</summary>
internal sealed class FakeNetwork(bool hasInternet = true) : INetworkStatus
{
    public bool HasInternet
    {
        get => hasInternet;
        set
        {
            hasInternet = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler? Changed;
}

/// <summary>Location as a test sets it, counting how often a fresh fix was asked for.</summary>
internal sealed class FakeLocation : ILocationSource
{
    public LocationAnswer LastKnown { get; set; } = new NoFix("none cached");

    public LocationAnswer Fresh { get; set; } = new NoFix("timed out");

    public bool Granted { get; set; } = true;

    public int FreshRequests { get; private set; }

    public bool Listening { get; private set; }

    public Task<LocationAnswer> LastKnownAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Granted ? LastKnown : new NoPermission());

    public Task<LocationAnswer> FreshAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        FreshRequests++;
        return Task.FromResult(Granted ? Fresh : new NoPermission());
    }

    public Task<bool> RequestPermissionAsync() => Task.FromResult(Granted = true);

    public Task<bool> StartListeningAsync(TimeSpan minimumTime, double minimumMetres) =>
        Task.FromResult(Listening = Granted);

    public void StopListening() => Listening = false;

    public void MoveTo(LocationFix fix)
    {
        LastKnown = fix;
        Moved?.Invoke(this, fix);
    }

    public event EventHandler<LocationFix>? Moved;
}

/// <summary>A compass a test turns by hand.</summary>
internal sealed class FakeCompass : ICompass
{
    public bool IsSupported => true;

    public bool Running { get; private set; }

    public void Start() => Running = true;

    public void Stop() => Running = false;

    public void Turn(double heading) => HeadingChanged?.Invoke(this, heading);

    public event EventHandler<double>? HeadingChanged;
}
