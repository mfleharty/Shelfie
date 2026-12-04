using System.Net;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Shelfie.Accessors.Geocoding;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Tests;

public class NominatimGeocoderTests
{
    private const string LincolnMatch = """[{"place_id":1,"lat":"40.7894","lon":"-96.7086","display_name":"Lincoln"}]""";

    private readonly FakeTimeProvider _clock = new();
    private readonly FakeNominatim _server = new();

    private NominatimGeocoder NewGeocoder(NominatimOptions? options = null)
        => new(new HttpClient(_server), options ?? new NominatimOptions(), _clock);

    [Fact]
    public async Task An_address_Nominatim_finds_resolves_to_its_coordinates()
    {
        _server.Reply = LincolnMatch;
        Assert.Equal(new GeoLocation(40.7894, -96.7086), await NewGeocoder().GeocodeAsync("12 O St, Lincoln NE"));
    }

    [Fact]
    public async Task An_address_Nominatim_cannot_find_does_not_resolve()
    {
        _server.Reply = "[]";
        Assert.Null(await NewGeocoder().GeocodeAsync("Atlantis"));
    }

    [Fact]
    public async Task The_address_is_sent_as_the_search_query()
    {
        await NewGeocoder().GeocodeAsync("  12 O St, Lincoln NE  ");
        var uri = Assert.Single(_server.Requests).RequestUri!;
        Assert.Equal("https://nominatim.openstreetmap.org/search", uri.GetLeftPart(UriPartial.Path));
        Assert.Contains("q=12%20O%20St%2C%20Lincoln%20NE", uri.Query);
        Assert.Contains("format=jsonv2", uri.Query);
    }

    [Fact]
    public async Task Every_request_carries_a_descriptive_User_Agent()
    {
        await NewGeocoder(new NominatimOptions { UserAgent = "Shelfie-test/2.0 (+https://example.com)" }).GeocodeAsync("Lincoln");
        Assert.Equal("Shelfie-test/2.0 (+https://example.com)", Assert.Single(_server.Requests).Headers.UserAgent.ToString());
    }

    [Fact]
    public async Task The_default_User_Agent_names_Shelfie()
    {
        await NewGeocoder().GeocodeAsync("Lincoln");
        Assert.StartsWith("Shelfie/", Assert.Single(_server.Requests).Headers.UserAgent.ToString());
    }

    [Fact]
    public async Task A_blank_address_does_not_resolve_and_sends_nothing()
    {
        Assert.Null(await NewGeocoder().GeocodeAsync("  "));
        Assert.Empty(_server.Requests);
    }

    [Fact]
    public async Task A_second_request_waits_until_a_second_after_the_first()
    {
        var geocoder = NewGeocoder();
        await geocoder.GeocodeAsync("Lincoln");

        var second = geocoder.GeocodeAsync("Omaha");
        _clock.Advance(TimeSpan.FromMilliseconds(999));
        Assert.False(second.IsCompleted);
        Assert.Single(_server.Requests);

        _clock.Advance(TimeSpan.FromMilliseconds(1));
        await second;
        Assert.Equal(2, _server.Requests.Count);
    }

    [Fact]
    public async Task A_request_a_second_after_the_last_one_goes_out_at_once()
    {
        var geocoder = NewGeocoder();
        await geocoder.GeocodeAsync("Lincoln");
        _clock.Advance(TimeSpan.FromSeconds(1));

        Assert.True(geocoder.GeocodeAsync("Omaha").IsCompleted);
        Assert.Equal(2, _server.Requests.Count);
    }

    [Fact]
    public async Task A_failed_request_still_counts_towards_the_limit()
    {
        var geocoder = NewGeocoder();
        _server.Status = HttpStatusCode.ServiceUnavailable;
        await Assert.ThrowsAsync<HttpRequestException>(() => geocoder.GeocodeAsync("Lincoln"));

        _server.Status = HttpStatusCode.OK;
        Assert.False(geocoder.GeocodeAsync("Omaha").IsCompleted);
        Assert.Single(_server.Requests);
    }

    /// <summary>Answers every request at once with <see cref="Reply"/>, and records what was sent.</summary>
    private sealed class FakeNominatim : HttpMessageHandler
    {
        public string Reply { get; set; } = LincolnMatch;
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(new HttpResponseMessage(Status)
            {
                Content = new StringContent(Reply, Encoding.UTF8, "application/json"),
            });
        }
    }
}

public class GeocoderRegistrationTests
{
    private static IGeocoder Resolve(GeocodingOptions? options)
        => new ServiceCollection()
            .AddShelfieAccessors("Data Source=unused.db", options)
            .BuildServiceProvider()
            .GetRequiredService<IGeocoder>();

    [Fact]
    public void The_stub_is_the_default_geocoder()
        => Assert.IsType<StubGeocoder>(Resolve(null));

    [Fact]
    public void Choosing_Nominatim_registers_the_Nominatim_geocoder()
        => Assert.IsType<NominatimGeocoder>(Resolve(new GeocodingOptions { Provider = GeocoderProvider.Nominatim }));

    [Fact]
    public void The_geocoder_is_shared_so_the_request_limit_covers_the_whole_app()
    {
        var services = new ServiceCollection()
            .AddShelfieAccessors("Data Source=unused.db", new GeocodingOptions { Provider = GeocoderProvider.Nominatim })
            .BuildServiceProvider();
        using var a = services.CreateScope();
        using var b = services.CreateScope();
        Assert.Same(a.ServiceProvider.GetRequiredService<IGeocoder>(), b.ServiceProvider.GetRequiredService<IGeocoder>());
    }
}
