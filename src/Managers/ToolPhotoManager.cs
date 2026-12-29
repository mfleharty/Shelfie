using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Managers;
using Shelfie.Contracts.Models;

namespace Shelfie.Managers;

public sealed class ToolPhotoManager(
    IToolAccessor tools,
    IToolPhotoAccessor photos,
    TimeProvider clock) : IToolPhotoManager
{
    // Each change reads a Tool's Photos and then writes based on what it read. Two at once could both see four
    // Photos and add a sixth, or both see none and add two Thumbnails, so they take turns. One lock for the
    // whole app is enough: the API is one process over one SQLite file, and Photo changes are rare.
    private static readonly SemaphoreSlim ChangeGate = new(1, 1);

    public async Task<IReadOnlyList<ToolPhoto>> ListAsync(Guid toolId, CancellationToken ct = default)
    {
        _ = await tools.GetAsync(toolId, ct) ?? throw new NotFoundException("Tool not found.");
        return await photos.ListByToolAsync(toolId, ct);
    }

    public async Task<PhotoContent> GetContentAsync(Guid photoId, CancellationToken ct = default)
    {
        var photo = await RequirePhotoAsync(photoId, ct);
        _ = await tools.GetAsync(photo.ToolId, ct) ?? throw new NotFoundException("Photo not found.");
        return await photos.GetContentAsync(photoId, ct) ?? throw new NotFoundException("Photo not found.");
    }

    public async Task<ToolPhoto> UploadAsync(Guid ownerId, Guid toolId, string fileName, Stream content, CancellationToken ct = default)
    {
        var tool = await RequireOwnedToolAsync(ownerId, toolId, "Only the Owner can add Photos to this Tool.", ct);

        var claimed = PhotoFormat.FromExtension(fileName)
            ?? throw new RuleViolationException($"A Photo must be a {PhotoFormat.AllowedExtensions} file.");

        var bytes = await ReadUpToLimitAsync(content, ct);
        if (bytes.Length == 0) throw new RuleViolationException("The Photo file is empty.");
        if (PhotoFormat.Sniff(bytes) != claimed)
            throw new RuleViolationException($"That file is not the image type its name says. A Photo must be a {PhotoFormat.AllowedExtensions} file.");

        return await OneChangeAtATimeAsync(async () =>
        {
            var existing = await photos.ListByToolAsync(tool.Id, ct);
            if (existing.Count >= ToolPhoto.MaxPerTool)
                throw new RuleViolationException($"A Tool can have at most {ToolPhoto.MaxPerTool} Photos. Delete one first.");

            var photo = new ToolPhoto(Guid.NewGuid(), tool.Id, claimed, IsThumbnail: existing.Count == 0, clock.GetUtcNow());
            await photos.AddAsync(photo, bytes, ct);
            return photo;
        }, ct);
    }

    public async Task<ToolPhoto> MakeThumbnailAsync(Guid ownerId, Guid photoId, CancellationToken ct = default)
    {
        var photo = await RequirePhotoAsync(photoId, ct);
        await RequireOwnedToolAsync(ownerId, photo.ToolId, "Only the Owner can choose this Tool's Thumbnail.", ct);

        return await OneChangeAtATimeAsync(async () =>
        {
            var changed = (await photos.ListByToolAsync(photo.ToolId, ct))
                .Where(p => p.IsThumbnail != (p.Id == photoId))
                .Select(p => p with { IsThumbnail = p.Id == photoId })
                .ToList();
            await photos.SaveManyAsync(changed, ct);
            return photo with { IsThumbnail = true };
        }, ct);
    }

    public async Task DeleteAsync(Guid ownerId, Guid photoId, CancellationToken ct = default)
    {
        var photo = await RequirePhotoAsync(photoId, ct);
        await RequireOwnedToolAsync(ownerId, photo.ToolId, "Only the Owner can delete this Tool's Photos.", ct);

        await OneChangeAtATimeAsync(async () =>
        {
            // Keep a Thumbnail while the Tool has any Photo, so browsing still shows one. Its replacement is
            // saved with the delete, so a failure cannot leave the Tool with Photos and no Thumbnail.
            var remaining = (await photos.ListByToolAsync(photo.ToolId, ct)).Where(p => p.Id != photo.Id).ToList();
            var promoted = remaining.Count > 0 && !remaining.Any(p => p.IsThumbnail)
                ? remaining[0] with { IsThumbnail = true }
                : null;
            await photos.DeleteAsync(photo.Id, promoted, ct);
        }, ct);
    }

    private static async Task<T> OneChangeAtATimeAsync<T>(Func<Task<T>> change, CancellationToken ct)
    {
        await ChangeGate.WaitAsync(ct);
        try { return await change(); }
        finally { ChangeGate.Release(); }
    }

    private static Task OneChangeAtATimeAsync(Func<Task> change, CancellationToken ct)
        => OneChangeAtATimeAsync(async () => { await change(); return true; }, ct);

    private async Task<ToolPhoto> RequirePhotoAsync(Guid photoId, CancellationToken ct)
        => await photos.GetAsync(photoId, ct) ?? throw new NotFoundException("Photo not found.");

    private async Task<Tool> RequireOwnedToolAsync(Guid ownerId, Guid toolId, string forbidden, CancellationToken ct)
    {
        var tool = await tools.GetAsync(toolId, ct) ?? throw new NotFoundException("Tool not found.");
        if (tool.OwnerId != ownerId) throw new ForbiddenException(forbidden);
        return tool;
    }

    // Reads one byte past the limit so an oversized file is refused without reading all of it.
    private static async Task<byte[]> ReadUpToLimitAsync(Stream content, CancellationToken ct)
    {
        var buffer = new byte[ToolPhoto.MaxBytes + 1];
        var total = 0;
        int read;
        while (total < buffer.Length && (read = await content.ReadAsync(buffer.AsMemory(total), ct)) > 0)
            total += read;
        if (total > ToolPhoto.MaxBytes)
            throw new RuleViolationException($"A Photo can be at most {ToolPhoto.MaxMegabytes} MB.");
        return buffer[..total];
    }
}
