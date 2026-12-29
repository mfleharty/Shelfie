using Microsoft.EntityFrameworkCore;
using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Models;

namespace Shelfie.Accessors.Data;

// Photo content is kept in the database beside its details, so the demo has one file to delete and nothing to configure.
// Every query but GetContentAsync projects the details only, so listing never loads the content.
internal sealed class ToolPhotoAccessor(ShelfieDbContext db) : IToolPhotoAccessor
{
    public async Task<ToolPhoto?> GetAsync(Guid id, CancellationToken ct = default)
        => await Details(db.ToolPhotos.Where(x => x.Id == id)).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ToolPhoto>> ListByToolAsync(Guid toolId, CancellationToken ct = default)
        => Oldest(await Details(db.ToolPhotos.Where(x => x.ToolId == toolId)).ToListAsync(ct));

    public async Task<IReadOnlyList<ToolPhoto>> ListThumbnailsAsync(CancellationToken ct = default)
        => await Details(db.ToolPhotos.Where(x => x.IsThumbnail)).ToListAsync(ct);

    public async Task<PhotoContent?> GetContentAsync(Guid id, CancellationToken ct = default)
        => await db.ToolPhotos.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new PhotoContent(x.ContentType, x.Content))
            .FirstOrDefaultAsync(ct);

    public async Task AddAsync(ToolPhoto photo, byte[] content, CancellationToken ct = default)
    {
        var entity = ToolPhotoEntity.FromModel(photo, content);
        db.ToolPhotos.Add(entity);
        await db.SaveChangesAsync(ct);
        db.Entry(entity).State = EntityState.Detached; // later updates bypass the change tracker
    }

    public async Task SaveManyAsync(IReadOnlyList<ToolPhoto> photos, CancellationToken ct = default)
    {
        // Updated in place rather than loaded and saved, so the content is neither read nor rewritten.
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        foreach (var photo in photos)
            await UpdateAsync(photo, ct);
        await transaction.CommitAsync(ct);
    }

    public async Task DeleteAsync(Guid id, ToolPhoto? newThumbnail = null, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        await db.ToolPhotos.Where(x => x.Id == id).ExecuteDeleteAsync(ct);
        if (newThumbnail is not null) await UpdateAsync(newThumbnail, ct);
        await transaction.CommitAsync(ct);
    }

    private Task<int> UpdateAsync(ToolPhoto photo, CancellationToken ct)
        => db.ToolPhotos.Where(x => x.Id == photo.Id).ExecuteUpdateAsync(set => set
            .SetProperty(x => x.ToolId, photo.ToolId)
            .SetProperty(x => x.ContentType, photo.ContentType)
            .SetProperty(x => x.IsThumbnail, photo.IsThumbnail)
            .SetProperty(x => x.UploadedAt, photo.UploadedAt), ct);

    private static IQueryable<ToolPhoto> Details(IQueryable<ToolPhotoEntity> query)
        => query.AsNoTracking().Select(x => new ToolPhoto(x.Id, x.ToolId, x.ContentType, x.IsThumbnail, x.UploadedAt));

    // SQLite cannot order by a DateTimeOffset, so order in memory: a Tool has only a handful of Photos.
    private static List<ToolPhoto> Oldest(List<ToolPhoto> photos)
        => photos.OrderBy(p => p.UploadedAt).ThenBy(p => p.Id).ToList();
}
