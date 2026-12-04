using Microsoft.Extensions.Configuration;
using Shelfie.Accessors.Geocoding;

namespace Shelfie.API.Tests;

/// <summary>Checks that the <c>Geocoding</c> section binds the way Program.cs reads it.</summary>
public class GeocodingConfigurationTests
{
    private static GeocodingOptions? Bind(Dictionary<string, string?> settings)
        => new ConfigurationBuilder().AddInMemoryCollection(settings).Build()
            .GetSection("Geocoding").Get<GeocodingOptions>();

    [Fact]
    public void The_shipped_appsettings_choose_the_stub()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        var options = new ConfigurationBuilder().AddJsonFile(path).Build().GetSection("Geocoding").Get<GeocodingOptions>();
        Assert.Equal(GeocoderProvider.Stub, options!.Provider);
    }

    [Fact]
    public void Provider_Nominatim_selects_Nominatim_with_its_settings()
    {
        var options = Bind(new()
        {
            ["Geocoding:Provider"] = "Nominatim",
            ["Geocoding:Nominatim:BaseUrl"] = "https://nominatim.example.org/",
            ["Geocoding:Nominatim:UserAgent"] = "Shelfie/1.0 (ops@example.org)",
        });
        Assert.Equal(GeocoderProvider.Nominatim, options!.Provider);
        Assert.Equal(new Uri("https://nominatim.example.org/"), options.Nominatim.BaseUrl);
        Assert.Equal("Shelfie/1.0 (ops@example.org)", options.Nominatim.UserAgent);
    }

    [Fact]
    public void Leaving_out_the_Nominatim_settings_keeps_the_public_server_and_User_Agent()
    {
        var options = Bind(new() { ["Geocoding:Provider"] = "Nominatim" });
        Assert.Equal(new NominatimOptions().BaseUrl, options!.Nominatim.BaseUrl);
        Assert.Equal(new NominatimOptions().UserAgent, options.Nominatim.UserAgent);
    }
}
