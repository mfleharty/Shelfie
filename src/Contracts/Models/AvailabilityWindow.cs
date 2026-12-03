namespace Shelfie.Contracts.Models;

/// <summary>A range of whole days (inclusive) during which a Tool can be reserved.</summary>
public sealed record AvailabilityWindow(
    Guid Id,
    Guid ToolId,
    DateOnly StartDate,
    DateOnly EndDate);
