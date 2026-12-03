using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Managers;

public interface IAvailabilityManager
{
    Task<IReadOnlyList<AvailabilityWindow>> ListAsync(Guid toolId, CancellationToken ct = default);

    /// <summary>Publishes a Window. Windows for one Tool cannot overlap.</summary>
    Task<AvailabilityWindow> PublishAsync(Guid ownerId, Guid toolId, DateOnly start, DateOnly end, CancellationToken ct = default);

    /// <summary>Removes a Window. Blocked if an Accepted Reservation lies inside it.</summary>
    Task RemoveAsync(Guid ownerId, Guid windowId, CancellationToken ct = default);
}
