using Microsoft.EntityFrameworkCore;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Data;

internal sealed class ReservationAccessor(ShelfieDbContext db) : IReservationAccessor
{
    public async Task<Reservation?> GetAsync(Guid id, CancellationToken ct = default)
        => (await db.Reservations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct))?.ToModel();

    public async Task<IReadOnlyList<Reservation>> ListByToolAsync(Guid toolId, CancellationToken ct = default)
        => (await db.Reservations.AsNoTracking().Where(x => x.ToolId == toolId).OrderBy(x => x.StartDate).ToListAsync(ct))
            .Select(x => x.ToModel()).ToList();

    public async Task<IReadOnlyList<Reservation>> ListByBorrowerAsync(Guid borrowerId, CancellationToken ct = default)
        => (await db.Reservations.AsNoTracking().Where(x => x.BorrowerId == borrowerId).OrderBy(x => x.StartDate).ToListAsync(ct))
            .Select(x => x.ToModel()).ToList();

    public async Task SaveAsync(Reservation reservation, CancellationToken ct = default)
    {
        await StageAsync(reservation, ct);
        await db.SaveChangesAsync(ct);
    }

    public async Task SaveManyAsync(IReadOnlyList<Reservation> reservations, CancellationToken ct = default)
    {
        foreach (var reservation in reservations) await StageAsync(reservation, ct);
        await db.SaveChangesAsync(ct);
    }

    private async Task StageAsync(Reservation reservation, CancellationToken ct)
    {
        var existing = await db.Reservations.FindAsync([reservation.Id], ct);
        if (existing is null) db.Reservations.Add(ReservationEntity.FromModel(reservation));
        else db.Entry(existing).CurrentValues.SetValues(ReservationEntity.FromModel(reservation));
    }
}
