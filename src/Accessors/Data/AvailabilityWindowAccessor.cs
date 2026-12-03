using Microsoft.EntityFrameworkCore;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Data;

internal sealed class AvailabilityWindowAccessor(ShelfieDbContext db) : IAvailabilityWindowAccessor
{
    public async Task<AvailabilityWindow?> GetAsync(Guid id, CancellationToken ct = default)
        => (await db.AvailabilityWindows.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct))?.ToModel();

    public async Task<IReadOnlyList<AvailabilityWindow>> ListByToolAsync(Guid toolId, CancellationToken ct = default)
        => (await db.AvailabilityWindows.AsNoTracking().Where(x => x.ToolId == toolId).OrderBy(x => x.StartDate).ToListAsync(ct))
            .Select(x => x.ToModel()).ToList();

    public async Task SaveAsync(AvailabilityWindow window, CancellationToken ct = default)
    {
        var existing = await db.AvailabilityWindows.FindAsync([window.Id], ct);
        if (existing is null) db.AvailabilityWindows.Add(AvailabilityWindowEntity.FromModel(window));
        else db.Entry(existing).CurrentValues.SetValues(AvailabilityWindowEntity.FromModel(window));
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var existing = await db.AvailabilityWindows.FindAsync([id], ct);
        if (existing is null) return;
        db.AvailabilityWindows.Remove(existing);
        await db.SaveChangesAsync(ct);
    }
}
