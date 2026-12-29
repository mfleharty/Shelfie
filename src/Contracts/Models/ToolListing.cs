namespace Shelfie.Contracts.Models;

/// <summary>
/// A Tool as shown to a Borrower, with its Owner's name, distance from the Borrower and the id of its
/// Thumbnail, if it has any Photos.
/// </summary>
public sealed record ToolListing(Tool Tool, string OwnerName, double DistanceMiles, Guid? ThumbnailPhotoId = null);
