using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Accessors;

/// <summary>Stores Tools' Photos and their file content.</summary>
public interface IToolPhotoAccessor
{
    /// <summary>Returns a Photo's details, or null when the Photo does not exist.</summary>
    Task<ToolPhoto?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Lists a Tool's Photos, oldest first.</summary>
    Task<IReadOnlyList<ToolPhoto>> ListByToolAsync(Guid toolId, CancellationToken ct = default);

    /// <summary>Lists every Thumbnail, for every Tool.</summary>
    Task<IReadOnlyList<ToolPhoto>> ListThumbnailsAsync(CancellationToken ct = default);

    /// <summary>Returns a Photo's file content, or null when the Photo does not exist.</summary>
    Task<PhotoContent?> GetContentAsync(Guid id, CancellationToken ct = default);

    /// <summary>Stores a new Photo with its file content.</summary>
    Task AddAsync(ToolPhoto photo, byte[] content, CancellationToken ct = default);

    /// <summary>Updates the given Photos' details, in one save. Their file content is left as it is.</summary>
    Task SaveManyAsync(IReadOnlyList<ToolPhoto> photos, CancellationToken ct = default);

    /// <summary>
    /// Deletes a Photo and its file content and, in the same save, updates the details of
    /// <paramref name="newThumbnail"/> when one is given. Deleting a Photo that does not exist is not an error.
    /// </summary>
    Task DeleteAsync(Guid id, ToolPhoto? newThumbnail = null, CancellationToken ct = default);
}
