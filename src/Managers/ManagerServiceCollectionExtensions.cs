using Microsoft.Extensions.DependencyInjection;
using Shelfie.Contracts.Managers;

namespace Shelfie.Managers;

public static class ManagerServiceCollectionExtensions
{
    /// <summary>Registers the Managers. Requires the Accessors and a <see cref="TimeProvider"/> to be registered.</summary>
    public static IServiceCollection AddShelfieManagers(this IServiceCollection services)
    {
        services.AddScoped<IUserManager, UserManager>();
        services.AddScoped<IToolManager, ToolManager>();
        services.AddScoped<IToolPhotoManager, ToolPhotoManager>();
        services.AddScoped<IAvailabilityManager, AvailabilityManager>();
        services.AddScoped<IReservationManager, ReservationManager>();
        return services;
    }
}
