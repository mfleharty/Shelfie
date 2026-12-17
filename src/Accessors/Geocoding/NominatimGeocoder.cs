using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Geocoding;

/// <summary>
/// Resolves an address with OpenStreetMap's Nominatim search. Requests go out one at a time, at least
/// a second apart, and carry a descriptive User-Agent, as Nominatim's usage policy requires.
/// </summary>
internal sealed class NominatimGeocoder(HttpClient http, NominatimOptions options, TimeProvider clock) : IGeocoder, IDisposable
{
    internal static readonly TimeSpan MinimumInterval = TimeSpan.FromSeconds(1);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private long? _lastRequestAt;

    public async Task<GeoLocation?> GeocodeAsync(string address, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(address)) return null;

        await _gate.WaitAsync(ct);
        try
        {
            await WaitForTurnAsync(ct);
            try
            {
                return await SearchAsync(address.Trim(), ct);
            }
            finally
            {
                // Timestamps, not GetUtcNow: the demo clock moves "now" by whole days, which must not change the spacing.
                _lastRequestAt = clock.GetTimestamp();
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task WaitForTurnAsync(CancellationToken ct)
    {
        if (_lastRequestAt is not { } last) return;
        var wait = MinimumInterval - clock.GetElapsedTime(last);
        if (wait > TimeSpan.Zero) await Task.Delay(wait, clock, ct);
    }

    private async Task<GeoLocation?> SearchAsync(string address, CancellationToken ct)
    {
        var uri = new Uri(options.BaseUrl, $"search?format=jsonv2&limit=1&q={Uri.EscapeDataString(address)}");
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.UserAgent.ParseAdd(options.UserAgent);

        using var response = await http.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var places = await response.Content.ReadFromJsonAsync<List<Place>>(ct);
        return places is [var place, ..] ? place.ToModel() : null;
    }

    public void Dispose() => _gate.Dispose();

    // Nominatim returns coordinates as strings.
    private sealed record Place([property: JsonPropertyName("lat")] string Lat, [property: JsonPropertyName("lon")] string Lon)
    {
        public GeoLocation ToModel() => new(
            double.Parse(Lat, CultureInfo.InvariantCulture),
            double.Parse(Lon, CultureInfo.InvariantCulture));
    }
}
