using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Accessors;

public interface IGeocoder
{
    /// <summary>Resolves an address to coordinates, or null if it does not resolve to a real place.</summary>
    Task<GeoLocation?> GeocodeAsync(string address, CancellationToken ct = default);
}
