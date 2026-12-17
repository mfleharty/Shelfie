using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Managers;

public interface IToolManager
{
    Task<Tool> AddAsync(Guid ownerId, string name, string description, Category category, string? photoUrl, CancellationToken ct = default);
    Task<IReadOnlyList<Tool>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default);

    /// <summary>Lists Tools within the Radius of the Borrower's Residence, excluding the Borrower's own.</summary>
    Task<IReadOnlyList<ToolListing>> ListVisibleAsync(Guid borrowerId, CancellationToken ct = default);

    /// <summary>Deletes an Owner's Tool, declining its Pending Reservations and deleting its Availability Windows.</summary>
    Task DeleteAsync(Guid ownerId, Guid toolId, CancellationToken ct = default);
}
