using Microsoft.EntityFrameworkCore;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Data;

internal sealed class UserAccessor(ShelfieDbContext db) : IUserAccessor
{
    public async Task<User?> GetAsync(Guid id, CancellationToken ct = default)
        => (await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct))?.ToModel();

    public async Task<IReadOnlyList<User>> ListAsync(CancellationToken ct = default)
        => (await db.Users.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct)).Select(x => x.ToModel()).ToList();

    public async Task SaveAsync(User user, CancellationToken ct = default)
    {
        var existing = await db.Users.FindAsync([user.Id], ct);
        if (existing is null) db.Users.Add(UserEntity.FromModel(user));
        else db.Entry(existing).CurrentValues.SetValues(UserEntity.FromModel(user));
        await db.SaveChangesAsync(ct);
    }
}
