using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shelfie.Accessors.Geocoding;
using Shelfie.Contracts.Accessors;

namespace Shelfie.Accessors.Tests;

/// <summary>Checks that the <c>Geocoding</c> configuration section chooses and configures the geocoder.</summary>
public class GeocoderRegistrationTests
{
    private static IServiceProvider Build(Dictionary<string, string?>? settings)
        => new ServiceCollection()
            .AddShelfieAccessors(
                "Data Source=unused.db",
                settings is null ? null : new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .BuildServiceProvider();

    private static IGeocoder Resolve(Dictionary<string, string?>? settings)
        => Build(settings).GetRequiredService<IGeocoder>();

    private static NominatimOptions NominatimOptionsOf(Dictionary<string, string?> settings)
        => new ConfigurationBuilder().AddInMemoryCollection(settings).Build()
            .GetSection("Geocoding").Get<GeocodingOptions>()!.Nominatim;

    [Fact]
    public void The_stub_is_the_default_geocoder()
        => Assert.IsType<StubGeocoder>(Resolve(null));

    [Fact]
    public void Leaving_out_the_Geocoding_section_chooses_the_stub()
        => Assert.IsType<StubGeocoder>(Resolve(new()));

    [Fact]
    public void Provider_Nominatim_registers_the_Nominatim_geocoder()
        => Assert.IsType<NominatimGeocoder>(Resolve(new() { ["Geocoding:Provider"] = "Nominatim" }));

    [Fact]
    public void An_unknown_provider_fails_at_startup()
        => Assert.Throws<InvalidOperationException>(() => Resolve(new() { ["Geocoding:Provider"] = "Nowhere" }));

    [Fact]
    public void The_geocoder_is_shared_so_the_request_limit_covers_the_whole_app()
    {
        var services = Build(new() { ["Geocoding:Provider"] = "Nominatim" });
        using var a = services.CreateScope();
        using var b = services.CreateScope();
        Assert.Same(a.ServiceProvider.GetRequiredService<IGeocoder>(), b.ServiceProvider.GetRequiredService<IGeocoder>());
    }

    [Fact]
    public void The_Nominatim_settings_bind_from_configuration()
    {
        var options = NominatimOptionsOf(new()
        {
            ["Geocoding:Provider"] = "Nominatim",
            ["Geocoding:Nominatim:BaseUrl"] = "https://nominatim.example.org/",
            ["Geocoding:Nominatim:UserAgent"] = "Shelfie/1.0 (ops@example.org)",
        });
        Assert.Equal(new Uri("https://nominatim.example.org/"), options.BaseUrl);
        Assert.Equal("Shelfie/1.0 (ops@example.org)", options.UserAgent);
    }

    [Fact]
    public void Leaving_out_the_Nominatim_settings_keeps_the_public_server_and_User_Agent()
    {
        var options = NominatimOptionsOf(new() { ["Geocoding:Provider"] = "Nominatim" });
        Assert.Equal(new NominatimOptions().BaseUrl, options.BaseUrl);
        Assert.Equal(new NominatimOptions().UserAgent, options.UserAgent);
    }
}
