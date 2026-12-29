using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Managers.Tests.Fakes;

internal sealed class InMemoryToolPhotoAccessor : IToolPhotoAccessor
{
    private readonly Dictionary<Guid, (ToolPhoto Photo, byte[] Content)> _items = [];

    public Task<ToolPhoto?> GetAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(_items.TryGetValue(id, out var item) ? item.Photo : null);

    public Task<IReadOnlyList<ToolPhoto>> ListByToolAsync(Guid toolId, CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<ToolPhoto>>(_items.Values.Select(i => i.Photo).Where(p => p.ToolId == toolId)
            .OrderBy(p => p.UploadedAt).ThenBy(p => p.Id).ToList());

    public Task<IReadOnlyList<ToolPhoto>> ListThumbnailsAsync(CancellationToken ct = default)
        => Task.FromResult<IReadOnlyList<ToolPhoto>>(_items.Values.Select(i => i.Photo).Where(p => p.IsThumbnail).ToList());

    public Task<PhotoContent?> GetContentAsync(Guid id, CancellationToken ct = default)
        => Task.FromResult(_items.TryGetValue(id, out var item) ? new PhotoContent(item.Photo.ContentType, item.Content) : null);

    public Task AddAsync(ToolPhoto photo, byte[] content, CancellationToken ct = default)
    {
        _items[photo.Id] = (photo, content);
        return Task.CompletedTask;
    }

    public Task SaveManyAsync(IReadOnlyList<ToolPhoto> photos, CancellationToken ct = default)
    {
        foreach (var photo in photos)
            if (_items.TryGetValue(photo.Id, out var item)) _items[photo.Id] = (photo, item.Content);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, ToolPhoto? newThumbnail = null, CancellationToken ct = default)
    {
        _items.Remove(id);
        return newThumbnail is null ? Task.CompletedTask : SaveManyAsync([newThumbnail], ct);
    }
}
