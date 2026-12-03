namespace Shelfie.Contracts.Models;

/// <summary>A physical item an Owner offers to lend. Located at its Owner's Residence.</summary>
public sealed record Tool(
    Guid Id,
    Guid OwnerId,
    string Name,
    string Description,
    Category Category,
    string? PhotoUrl);
