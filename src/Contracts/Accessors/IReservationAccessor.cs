using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Accessors;

public interface IReservationAccessor
{
    Task<Reservation?> GetAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Reservation>> ListByToolAsync(Guid toolId, CancellationToken ct = default);
    Task<IReadOnlyList<Reservation>> ListByBorrowerAsync(Guid borrowerId, CancellationToken ct = default);
    Task SaveAsync(Reservation reservation, CancellationToken ct = default);

    /// <summary>Saves every Reservation together, so either all of them are stored or none are.</summary>
    Task SaveManyAsync(IReadOnlyList<Reservation> reservations, CancellationToken ct = default);
}
