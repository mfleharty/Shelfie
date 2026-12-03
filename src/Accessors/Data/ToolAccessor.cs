using Microsoft.EntityFrameworkCore;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Data;

internal sealed class ToolAccessor(ShelfieDbContext db) : IToolAccessor
{
    public async Task<Tool?> GetAsync(Guid id, CancellationToken ct = default)
        => (await db.Tools.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct))?.ToModel();

    public async Task<IReadOnlyList<Tool>> ListAsync(CancellationToken ct = default)
        => (await db.Tools.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct)).Select(x => x.ToModel()).ToList();

    public async Task<IReadOnlyList<Tool>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default)
        => (await db.Tools.AsNoTracking().Where(x => x.OwnerId == ownerId).OrderBy(x => x.Name).ToListAsync(ct))
            .Select(x => x.ToModel()).ToList();

    public async Task SaveAsync(Tool tool, CancellationToken ct = default)
    {
        var existing = await db.Tools.FindAsync([tool.Id], ct);
        if (existing is null) db.Tools.Add(ToolEntity.FromModel(tool));
        else db.Entry(existing).CurrentValues.SetValues(ToolEntity.FromModel(tool));
        await db.SaveChangesAsync(ct);
    }
}
