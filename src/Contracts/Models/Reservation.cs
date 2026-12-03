namespace Shelfie.Contracts.Models;

/// <summary>A Borrower's request to hold a Tool for a range of whole days (inclusive).</summary>
public sealed record Reservation(
    Guid Id,
    Guid ToolId,
    Guid BorrowerId,
    DateOnly StartDate,
    DateOnly EndDate,
    ReservationStatus Status);
