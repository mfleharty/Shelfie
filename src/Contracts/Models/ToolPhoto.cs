namespace Shelfie.Contracts.Models;

/// <summary>A Photo of a Tool, without its file content. At most one Photo per Tool is the Thumbnail.</summary>
public sealed record ToolPhoto(
    Guid Id,
    Guid ToolId,
    string ContentType,
    bool IsThumbnail,
    DateTimeOffset UploadedAt)
{
    /// <summary>The most Photos one Tool can have.</summary>
    public const int MaxPerTool = 5;

    /// <summary>The largest a Photo's file can be, in megabytes.</summary>
    public const int MaxMegabytes = 5;

    /// <summary>The largest a Photo's file can be, in bytes.</summary>
    public const int MaxBytes = MaxMegabytes * 1024 * 1024;
}
