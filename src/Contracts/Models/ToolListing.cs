namespace Shelfie.Contracts.Models;

/// <summary>A Tool as shown to a Borrower, with its Owner's name and distance from the Borrower.</summary>
public sealed record ToolListing(Tool Tool, string OwnerName, double DistanceMiles);
