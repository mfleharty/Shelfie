using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Managers;

/// <summary>The use cases for a Tool's Photos: adding, viewing, choosing the Thumbnail and deleting.</summary>
public interface IToolPhotoManager
{
    /// <summary>Lists a Tool's Photos, oldest first.</summary>
    Task<IReadOnlyList<ToolPhoto>> ListAsync(Guid toolId, CancellationToken ct = default);

    /// <summary>Returns a Photo's file content.</summary>
    Task<PhotoContent> GetContentAsync(Guid photoId, CancellationToken ct = default);

    /// <summary>Adds a Photo to an Owner's Tool. A Tool's first Photo becomes its Thumbnail.</summary>
    Task<ToolPhoto> UploadAsync(Guid ownerId, Guid toolId, string fileName, Stream content, CancellationToken ct = default);

    /// <summary>Makes a Photo its Tool's Thumbnail, in place of the previous one.</summary>
    Task<ToolPhoto> MakeThumbnailAsync(Guid ownerId, Guid photoId, CancellationToken ct = default);

    /// <summary>Deletes a Photo. When it was the Thumbnail, the oldest remaining Photo becomes the Thumbnail.</summary>
    Task DeleteAsync(Guid ownerId, Guid photoId, CancellationToken ct = default);
}
