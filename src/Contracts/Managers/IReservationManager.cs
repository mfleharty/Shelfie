using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Managers;

public interface IReservationManager
{
    /// <summary>Requests a Pending Reservation inside a single Availability Window and within the Radius.</summary>
    Task<Reservation> RequestAsync(Guid borrowerId, Guid toolId, DateOnly start, DateOnly end, CancellationToken ct = default);

    Task<Reservation> AcceptAsync(Guid ownerId, Guid reservationId, CancellationToken ct = default);
    Task<Reservation> DeclineAsync(Guid ownerId, Guid reservationId, CancellationToken ct = default);

    /// <summary>Cancels a Pending Reservation (Borrower only) or an Accepted one (Owner or Borrower, up to the Cancellation Cutoff).</summary>
    Task<Reservation> CancelAsync(Guid userId, Guid reservationId, CancellationToken ct = default);

    Task<IReadOnlyList<Reservation>> ListForBorrowerAsync(Guid borrowerId, CancellationToken ct = default);
    Task<IReadOnlyList<Reservation>> ListForToolAsync(Guid toolId, CancellationToken ct = default);
}
