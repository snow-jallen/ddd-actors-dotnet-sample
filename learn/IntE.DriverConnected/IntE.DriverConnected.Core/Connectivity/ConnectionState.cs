namespace IntE.DriverConnected.Core.Connectivity;

/// <summary>
/// How the Find a charger screen came by what it shows. "Connected" and "reachable" are two
/// cases, because a phone can have a network and still not reach the server.
/// </summary>
public union ConnectionState(Online, NoNetwork, ServerUnreachable);

/// <summary>The last request was answered: the list is current.</summary>
public sealed record Online;

/// <summary>The phone reports no network, so no request was made.</summary>
public sealed record NoNetwork;

/// <summary>The phone has a network, but the last request got no answer it can trust.</summary>
public sealed record ServerUnreachable(string Reason);

/// <summary>The banner above the list, in the driver's words.</summary>
public static class ConnectionText
{
    public static string? For(ConnectionState state, DateTimeOffset? cachedAt) => state switch
    {
        Online => null,
        NoNetwork => $"You are offline. {Shown(cachedAt)}",
        ServerUnreachable => $"Ohmline cannot be reached right now. {Shown(cachedAt)}",
        null => throw new InvalidOperationException("The state is default: it holds no case."),
    };

    private static string Shown(DateTimeOffset? cachedAt) => cachedAt is { } at
        ? $"Availability as of {at:HH:mm} may have changed."
        : "No chargers saved on this phone yet.";
}
