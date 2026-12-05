using System.Globalization;
using IntE.DriverConnected.Core.Api;
using IntE.DriverConnected.Core.Location;

namespace IntE.DriverConnected.Core.FindCharger;

/// <summary>One row of the Find a charger list, ready to bind.</summary>
public sealed record NearbyCharger(
    string Id,
    string Name,
    string Availability,
    double? Metres,
    double? Bearing,
    bool IsFavourite)
{
    public string Distance => Metres switch
    {
        null => "",
        < 1000 => $"{Metres:0} m",
        _ => string.Format(CultureInfo.CurrentCulture, "{0:0.0} km", Metres / 1000),
    };

    public string FavouriteMark => IsFavourite ? "★" : "☆";

    public static NearbyCharger From(
        ChargePointSummary charger, GeoPoint? here, IReadOnlySet<string> favourites)
    {
        var at = new GeoPoint(charger.Latitude, charger.Longitude);
        return new NearbyCharger(
            charger.Id,
            charger.Name,
            $"{charger.AvailableConnectors} of {charger.Connectors} connectors available",
            here?.MetresTo(at),
            here?.BearingTo(at),
            favourites.Contains(charger.Id));
    }
}
