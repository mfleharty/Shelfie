using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shelfie.Accessors.Data;
using Shelfie.Accessors.Geocoding;
using Shelfie.Contracts.Accessors;

namespace Shelfie.Accessors;

public static class AccessorServiceCollectionExtensions
{
    /// <summary>
    /// Registers the SQLite-backed Accessors, the geocoder chosen by the <c>Geocoding</c> section of
    /// <paramref name="configuration"/> (the stub when absent) and a system <see cref="TimeProvider"/>.
    /// </summary>
    public static IServiceCollection AddShelfieAccessors(
        this IServiceCollection services, string connectionString, IConfiguration? configuration = null)
    {
        services.AddDbContext<ShelfieDbContext>(o => o.UseSqlite(connectionString));
        services.AddScoped<IUserAccessor, UserAccessor>();
        services.AddScoped<IToolAccessor, ToolAccessor>();
        services.AddScoped<IAvailabilityWindowAccessor, AvailabilityWindowAccessor>();
        services.AddScoped<IReservationAccessor, ReservationAccessor>();
        services.AddScoped<IToolPhotoAccessor, ToolPhotoAccessor>();
        services.TryAddSingleton(TimeProvider.System);
        AddGeocoder(services, configuration?.GetSection("Geocoding").Get<GeocodingOptions>() ?? new GeocodingOptions());
        return services;
    }

    private static void AddGeocoder(IServiceCollection services, GeocodingOptions geocoding)
    {
        switch (geocoding.Provider)
        {
            case GeocoderProvider.Stub:
                services.AddSingleton<IGeocoder, StubGeocoder>();
                break;
            case GeocoderProvider.Nominatim:
                // One long-lived client, so the geocoder's one-request-per-second throttle covers the whole app.
                services.AddSingleton<IGeocoder>(sp => new NominatimGeocoder(
                    // A short timeout, because a slow reply holds the throttle and so delays every other Residence save.
                    new HttpClient(new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(15) })
                    {
                        Timeout = TimeSpan.FromSeconds(10),
                    },
                    geocoding.Nominatim,
                    sp.GetRequiredService<TimeProvider>()));
                break;
            default:
                throw new InvalidOperationException($"Unknown geocoder provider '{geocoding.Provider}'.");
        }
    }

    /// <summary>Creates the database if it does not exist. Demo-grade: no migrations.</summary>
    public static async Task EnsureShelfieDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShelfieDbContext>();
        await db.Database.EnsureCreatedAsync(ct);
    }
}
