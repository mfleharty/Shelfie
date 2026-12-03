using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Shelfie.Accessors.Data;
using Shelfie.Accessors.Geocoding;
using Shelfie.Contracts.Accessors;

namespace Shelfie.Accessors;

public static class AccessorServiceCollectionExtensions
{
    /// <summary>Registers the SQLite-backed Accessors, the stub geocoder and a system <see cref="TimeProvider"/>.</summary>
    public static IServiceCollection AddShelfieAccessors(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<ShelfieDbContext>(o => o.UseSqlite(connectionString));
        services.AddScoped<IUserAccessor, UserAccessor>();
        services.AddScoped<IToolAccessor, ToolAccessor>();
        services.AddScoped<IAvailabilityWindowAccessor, AvailabilityWindowAccessor>();
        services.AddScoped<IReservationAccessor, ReservationAccessor>();
        services.AddSingleton<IGeocoder, StubGeocoder>();
        services.TryAddSingleton(TimeProvider.System);
        return services;
    }

    /// <summary>Creates the database if it does not exist. Demo-grade: no migrations.</summary>
    public static async Task EnsureShelfieDatabaseAsync(this IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ShelfieDbContext>();
        await db.Database.EnsureCreatedAsync(ct);
    }
}
