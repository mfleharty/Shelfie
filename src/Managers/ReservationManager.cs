using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Managers;
using Shelfie.Contracts.Models;

namespace Shelfie.Managers;

public sealed class ReservationManager(
    IUserAccessor users,
    IToolAccessor tools,
    IAvailabilityWindowAccessor windows,
    IReservationAccessor reservations,
    TimeProvider clock) : IReservationManager
{
    public async Task<Reservation> RequestAsync(Guid borrowerId, Guid toolId, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        var borrower = await users.GetAsync(borrowerId, ct) ?? throw new NotFoundException("Borrower not found.");
        var tool = await tools.GetAsync(toolId, ct) ?? throw new NotFoundException("Tool not found.");
        var owner = await users.GetAsync(tool.OwnerId, ct) ?? throw new NotFoundException("Owner not found.");

        if (tool.OwnerId == borrowerId) throw new RuleViolationException("You cannot reserve your own Tool.");
        if (end < start) throw new RuleViolationException("A Reservation's end date cannot be before its start date.");
        if (start < Today()) throw new RuleViolationException("A Reservation cannot start in the past.");

        if (!Radius.IsWithin(borrower.ResidenceLocation, owner.ResidenceLocation))
            throw new RuleViolationException($"This Tool is outside your {Radius.Miles:0}-mile Radius.");

        await EnsureBookableAsync(toolId, start, end, excludeReservationId: null, ct);

        var reservation = new Reservation(Guid.NewGuid(), toolId, borrowerId, start, end, ReservationStatus.Pending);
        await reservations.SaveAsync(reservation, ct);
        return reservation;
    }

    public async Task<Reservation> AcceptAsync(Guid ownerId, Guid reservationId, CancellationToken ct = default)
    {
        var reservation = await RequirePendingForOwnerAsync(ownerId, reservationId, ct);

        // Pending Reservations hold no days, so re-check at acceptance time.
        await EnsureBookableAsync(reservation.ToolId, reservation.StartDate, reservation.EndDate, reservation.Id, ct);

        var accepted = reservation with { Status = ReservationStatus.Accepted };
        var declined = (await OverlappingAsync(accepted.ToolId, ReservationStatus.Pending, accepted.StartDate, accepted.EndDate, accepted.Id, ct))
            .Select(r => r with { Status = ReservationStatus.Declined })
            .ToList();
        await reservations.SaveManyAsync([accepted, .. declined], ct);
        return accepted;
    }

    public async Task<Reservation> DeclineAsync(Guid ownerId, Guid reservationId, CancellationToken ct = default)
    {
        var reservation = await RequirePendingForOwnerAsync(ownerId, reservationId, ct);
        var declined = reservation with { Status = ReservationStatus.Declined };
        await reservations.SaveAsync(declined, ct);
        return declined;
    }

    public async Task<Reservation> CancelAsync(Guid userId, Guid reservationId, CancellationToken ct = default)
    {
        var reservation = await reservations.GetAsync(reservationId, ct) ?? throw new NotFoundException("Reservation not found.");
        var tool = await tools.GetAsync(reservation.ToolId, ct) ?? throw new NotFoundException("Tool not found.");
        var isOwner = tool.OwnerId == userId;
        var isBorrower = reservation.BorrowerId == userId;
        if (!isOwner && !isBorrower)
            throw new ForbiddenException("Only the Owner or the Borrower can cancel this Reservation.");

        switch (reservation.Status)
        {
            case ReservationStatus.Pending when !isBorrower:
                throw new RuleViolationException("An Owner cannot cancel a Pending Reservation; decline it instead.");
            case ReservationStatus.Pending:
                break;
            case ReservationStatus.Accepted when Today() >= reservation.StartDate:
                throw new RuleViolationException(
                    $"An Accepted Reservation can only be cancelled up to one day before its first day, {reservation.StartDate:ddd MMM d}.");
            case ReservationStatus.Accepted:
                break;
            default:
                throw new RuleViolationException($"Only a Pending or Accepted Reservation can be cancelled; this one is {reservation.Status}.");
        }

        var cancelled = reservation with { Status = ReservationStatus.Cancelled };
        await reservations.SaveAsync(cancelled, ct);
        return cancelled;
    }

    public Task<IReadOnlyList<Reservation>> ListForBorrowerAsync(Guid borrowerId, CancellationToken ct = default)
        => reservations.ListByBorrowerAsync(borrowerId, ct);

    public Task<IReadOnlyList<Reservation>> ListForToolAsync(Guid toolId, CancellationToken ct = default)
        => reservations.ListByToolAsync(toolId, ct);

    /// <summary>The days must fall inside one Availability Window and not overlap an Accepted Reservation.</summary>
    private async Task EnsureBookableAsync(Guid toolId, DateOnly start, DateOnly end, Guid? excludeReservationId, CancellationToken ct)
    {
        var insideWindow = (await windows.ListByToolAsync(toolId, ct))
            .Any(w => DateRange.Contains(w.StartDate, w.EndDate, start, end));
        if (!insideWindow)
            throw new RuleViolationException("The requested days must fall inside a single Availability Window.");

        var clash = (await OverlappingAsync(toolId, ReservationStatus.Accepted, start, end, excludeReservationId, ct)).Count > 0;
        if (clash)
            throw new RuleViolationException("Those days are already held by an Accepted Reservation.");
    }

    private async Task<IReadOnlyList<Reservation>> OverlappingAsync(
        Guid toolId, ReservationStatus status, DateOnly start, DateOnly end, Guid? excludeReservationId, CancellationToken ct)
        => (await reservations.ListByToolAsync(toolId, ct))
            .Where(r => r.Status == status
                        && r.Id != excludeReservationId
                        && DateRange.Overlaps(r.StartDate, r.EndDate, start, end))
            .ToList();

    private async Task<Reservation> RequirePendingForOwnerAsync(Guid ownerId, Guid reservationId, CancellationToken ct)
    {
        var reservation = await reservations.GetAsync(reservationId, ct) ?? throw new NotFoundException("Reservation not found.");
        var tool = await tools.GetAsync(reservation.ToolId, ct) ?? throw new NotFoundException("Tool not found.");
        if (tool.OwnerId != ownerId) throw new ForbiddenException("Only the Owner can respond to this Reservation.");
        if (reservation.Status != ReservationStatus.Pending)
            throw new RuleViolationException($"Only a Pending Reservation can be answered; this one is {reservation.Status}.");
        return reservation;
    }

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
