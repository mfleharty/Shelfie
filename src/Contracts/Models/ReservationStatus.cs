namespace Shelfie.Contracts.Models;

/// <summary>The lifecycle state of a Reservation. See GLOSSARY.md.</summary>
public enum ReservationStatus
{
    Pending = 1,
    Accepted = 2,
    Declined = 3,
    Cancelled = 4,
}
