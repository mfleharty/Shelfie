using Microsoft.EntityFrameworkCore;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Data;

internal sealed class ToolAccessor(ShelfieDbContext db) : IToolAccessor
{
    public async Task<Tool?> GetAsync(Guid id, CancellationToken ct = default)
        => (await db.Tools.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id && !x.IsRemoved, ct))?.ToModel();

    public async Task<IReadOnlyList<Tool>> ListAsync(CancellationToken ct = default)
        => (await db.Tools.AsNoTracking().Where(x => !x.IsRemoved).OrderBy(x => x.Name).ToListAsync(ct)).Select(x => x.ToModel()).ToList();

    public async Task<IReadOnlyList<Tool>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default)
        => (await db.Tools.AsNoTracking().Where(x => x.OwnerId == ownerId && !x.IsRemoved).OrderBy(x => x.Name).ToListAsync(ct))
            .Select(x => x.ToModel()).ToList();

    public async Task SaveAsync(Tool tool, CancellationToken ct = default)
    {
        var existing = await db.Tools.FindAsync([tool.Id], ct);
        if (existing is null) db.Tools.Add(ToolEntity.FromModel(tool));
        else
        {
            var updated = ToolEntity.FromModel(tool);
            updated.IsRemoved = existing.IsRemoved;
            db.Entry(existing).CurrentValues.SetValues(updated);
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveAsync(Guid id, CancellationToken ct = default)
    {
        var existing = await db.Tools.FindAsync([id], ct);
        if (existing is null) return;
        existing.IsRemoved = true;
        await db.SaveChangesAsync(ct);
    }
}
