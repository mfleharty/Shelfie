using Shelfie.Contracts.Models;

namespace Shelfie.Managers;

/// <summary>The fixed 50-mile Radius between a Borrower's Residence and a Tool's location.</summary>
public static class Radius
{
    public const double Miles = 50;

    private const double EarthRadiusMiles = 3958.8;

    /// <summary>Great-circle (haversine) distance between two points, in miles.</summary>
    public static double DistanceMiles(GeoLocation a, GeoLocation b)
    {
        var dLat = ToRadians(b.Latitude - a.Latitude);
        var dLon = ToRadians(b.Longitude - a.Longitude);
        var h = Math.Pow(Math.Sin(dLat / 2), 2)
                + Math.Cos(ToRadians(a.Latitude)) * Math.Cos(ToRadians(b.Latitude)) * Math.Pow(Math.Sin(dLon / 2), 2);
        return 2 * EarthRadiusMiles * Math.Asin(Math.Sqrt(h));
    }

    public static bool IsWithin(GeoLocation a, GeoLocation b) => DistanceMiles(a, b) <= Miles;

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
