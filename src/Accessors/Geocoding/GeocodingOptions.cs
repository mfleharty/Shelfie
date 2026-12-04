namespace Shelfie.Accessors.Geocoding;

/// <summary>Which geocoder resolves a Residence.</summary>
public enum GeocoderProvider
{
    /// <summary>The offline <see cref="StubGeocoder"/>, which knows a few postal codes.</summary>
    Stub,

    /// <summary>OpenStreetMap's Nominatim search service.</summary>
    Nominatim,
}

/// <summary>Chooses and configures the geocoder. Bound from the API's <c>Geocoding</c> configuration section.</summary>
public sealed class GeocodingOptions
{
    /// <summary>The geocoder to use. The stub is the default.</summary>
    public GeocoderProvider Provider { get; init; } = GeocoderProvider.Stub;

    /// <summary>Settings for <see cref="GeocoderProvider.Nominatim"/>.</summary>
    public NominatimOptions Nominatim { get; init; } = new();
}

/// <summary>Settings for the Nominatim geocoder.</summary>
public sealed class NominatimOptions
{
    /// <summary>The Nominatim server. Defaults to the public OpenStreetMap one.</summary>
    public Uri BaseUrl { get; init; } = new("https://nominatim.openstreetmap.org/");

    /// <summary>Identifies Shelfie to the server, as Nominatim's usage policy requires.</summary>
    public string UserAgent { get; init; } = "Shelfie/1.0 (tool-lending demo; +https://github.com/mfleharty/Shelfie)";
}
