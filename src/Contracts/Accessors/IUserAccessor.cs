using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Accessors;

public interface IUserAccessor
{
    Task<User?> GetAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<User>> ListAsync(CancellationToken ct = default);
    Task SaveAsync(User user, CancellationToken ct = default);
}
