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
    public const int MaxPhotosPerTool = 5;
    public const int MaxBytes = 5 * 1024 * 1024;

    public async Task<IReadOnlyList<ToolPhoto>> ListAsync(Guid toolId, CancellationToken ct = default)
    {
        _ = await tools.GetAsync(toolId, ct) ?? throw new NotFoundException("Tool not found.");
        return await photos.ListByToolAsync(toolId, ct);
    }

    public async Task<PhotoContent> GetContentAsync(Guid photoId, CancellationToken ct = default)
    {
        var photo = await photos.GetAsync(photoId, ct) ?? throw new NotFoundException("Photo not found.");
        _ = await tools.GetAsync(photo.ToolId, ct) ?? throw new NotFoundException("Photo not found.");
        return await photos.GetContentAsync(photoId, ct) ?? throw new NotFoundException("Photo not found.");
    }

    public async Task<ToolPhoto> UploadAsync(Guid ownerId, Guid toolId, string fileName, Stream content, CancellationToken ct = default)
    {
        var tool = await RequireOwnedToolAsync(ownerId, toolId, "Only the Owner can add Photos to this Tool.", ct);

        var existing = await photos.ListByToolAsync(tool.Id, ct);
        if (existing.Count >= MaxPhotosPerTool)
            throw new RuleViolationException($"A Tool can have at most {MaxPhotosPerTool} Photos. Delete one first.");

        var claimed = PhotoFormat.FromExtension(fileName)
            ?? throw new RuleViolationException($"A Photo must be a {PhotoFormat.AllowedExtensions} file.");

        var bytes = await ReadUpToLimitAsync(content, ct);
        if (bytes.Length == 0) throw new RuleViolationException("The Photo file is empty.");
        if (PhotoFormat.Sniff(bytes) != claimed)
            throw new RuleViolationException($"That file is not the image type its name says. A Photo must be a {PhotoFormat.AllowedExtensions} file.");

        var photo = new ToolPhoto(Guid.NewGuid(), tool.Id, claimed, IsThumbnail: existing.Count == 0, clock.GetUtcNow());
        await photos.AddAsync(photo, bytes, ct);
        return photo;
    }

    public async Task<ToolPhoto> MakeThumbnailAsync(Guid ownerId, Guid photoId, CancellationToken ct = default)
    {
        var photo = await photos.GetAsync(photoId, ct) ?? throw new NotFoundException("Photo not found.");
        await RequireOwnedToolAsync(ownerId, photo.ToolId, "Only the Owner can choose this Tool's Thumbnail.", ct);

        var changed = (await photos.ListByToolAsync(photo.ToolId, ct))
            .Where(p => p.IsThumbnail != (p.Id == photoId))
            .Select(p => p with { IsThumbnail = p.Id == photoId })
            .ToList();
        await photos.SaveManyAsync(changed, ct);
        return photo with { IsThumbnail = true };
    }

    public async Task DeleteAsync(Guid ownerId, Guid photoId, CancellationToken ct = default)
    {
        var photo = await photos.GetAsync(photoId, ct) ?? throw new NotFoundException("Photo not found.");
        await RequireOwnedToolAsync(ownerId, photo.ToolId, "Only the Owner can delete this Tool's Photos.", ct);

        await photos.DeleteAsync(photo.Id, ct);

        // Keep a Thumbnail while the Tool has any Photo, so browsing still shows one.
        var remaining = await photos.ListByToolAsync(photo.ToolId, ct);
        if (remaining.Count > 0 && !remaining.Any(p => p.IsThumbnail))
            await photos.SaveManyAsync([remaining[0] with { IsThumbnail = true }], ct);
    }

    private async Task<Tool> RequireOwnedToolAsync(Guid ownerId, Guid toolId, string forbidden, CancellationToken ct)
    {
        var tool = await tools.GetAsync(toolId, ct) ?? throw new NotFoundException("Tool not found.");
        if (tool.OwnerId != ownerId) throw new ForbiddenException(forbidden);
        return tool;
    }

    // Reads one byte past the limit so an oversized file is refused without reading all of it.
    private static async Task<byte[]> ReadUpToLimitAsync(Stream content, CancellationToken ct)
    {
        var buffer = new byte[MaxBytes + 1];
        var total = 0;
        int read;
        while (total < buffer.Length && (read = await content.ReadAsync(buffer.AsMemory(total), ct)) > 0)
            total += read;
        if (total > MaxBytes)
            throw new RuleViolationException($"A Photo can be at most {MaxBytes / (1024 * 1024)} MB.");
        return buffer[..total];
    }
}
