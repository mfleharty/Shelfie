using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Accessors;

public interface IToolAccessor
{
    Task<Tool?> GetAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Tool>> ListAsync(CancellationToken ct = default);
    Task<IReadOnlyList<Tool>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default);
    Task SaveAsync(Tool tool, CancellationToken ct = default);
}
