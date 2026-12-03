using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Accessors;

public interface IAvailabilityWindowAccessor
{
    Task<AvailabilityWindow?> GetAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<AvailabilityWindow>> ListByToolAsync(Guid toolId, CancellationToken ct = default);
    Task SaveAsync(AvailabilityWindow window, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
