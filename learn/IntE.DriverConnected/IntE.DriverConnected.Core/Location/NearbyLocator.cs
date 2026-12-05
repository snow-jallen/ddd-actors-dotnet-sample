namespace IntE.DriverConnected.Core.Location;

/// <summary>
/// Finds the phone for the Find a charger screen at the least cost (section E.6): the last
/// known fix when it is recent and close enough, a fresh one only when it is not.
/// </summary>
public sealed class NearbyLocator(ILocationSource source, TimeProvider clock)
{
    /// <summary>A last known fix younger than this is good enough to sort chargers.</summary>
    public static readonly TimeSpan RecentEnough = TimeSpan.FromMinutes(2);

    /// <summary>And it must be at least this accurate: about a street.</summary>
    public const double CloseEnoughMetres = 250;

    /// <summary>How long a fresh fix may take before the screen gives up on it.</summary>
    public static readonly TimeSpan FreshTimeout = TimeSpan.FromSeconds(10);

    public async Task<LocationAnswer> LocateAsync(CancellationToken cancellationToken)
    {
        var last = await source.LastKnownAsync(cancellationToken);
        if (last.Value is NoPermission || last.Value is LocationFix known && GoodEnough(known))
        {
            return last;
        }

        var fresh = await source.FreshAsync(FreshTimeout, cancellationToken);
        // An old fix still sorts chargers better than none.
        return fresh.Value is NoFix && last.Value is LocationFix ? last : fresh;
    }

    private bool GoodEnough(LocationFix fix) =>
        clock.GetUtcNow() - fix.Timestamp <= RecentEnough
        && fix.AccuracyMetres is <= CloseEnoughMetres;
}
