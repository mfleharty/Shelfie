namespace Shelfie.Contracts.Models;

/// <summary>A Photo of a Tool, without its file content. At most one Photo per Tool is the Thumbnail.</summary>
public sealed record ToolPhoto(
    Guid Id,
    Guid ToolId,
    string ContentType,
    bool IsThumbnail,
    DateTimeOffset UploadedAt);
