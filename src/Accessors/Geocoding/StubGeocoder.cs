using System.Text.RegularExpressions;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Geocoding;

/// <summary>
/// Offline geocoder for demos. Resolves an address by the first 5-digit postal code it contains,
/// using a small built-in table around Lincoln, Nebraska. Unknown codes do not resolve.
/// </summary>
internal sealed partial class StubGeocoder : IGeocoder
{
    private static readonly Dictionary<string, GeoLocation> PostalCodes = new()
    {
        ["68502"] = new(40.7894, -96.7086), // Lincoln (south)
        ["68510"] = new(40.8300, -96.6300), // Lincoln (east)
        ["68516"] = new(40.7400, -96.6600), // Lincoln (southeast)
        ["68462"] = new(40.9170, -96.5300), // Waverly
        ["68310"] = new(40.2680, -96.7470), // Beatrice
        ["68102"] = new(41.2565, -95.9345), // Omaha (just beyond 50 miles of Lincoln)
        ["64105"] = new(39.1050, -94.5830), // Kansas City
    };

    public Task<GeoLocation?> GeocodeAsync(string address, CancellationToken ct = default)
    {
        var match = PostalCodePattern().Match(address ?? "");
        GeoLocation? result = match.Success && PostalCodes.TryGetValue(match.Value, out var loc) ? loc : null;
        return Task.FromResult(result);
    }

    [GeneratedRegex(@"\b\d{5}\b")]
    private static partial Regex PostalCodePattern();
}
