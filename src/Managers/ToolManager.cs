using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Managers;
using Shelfie.Contracts.Models;

namespace Shelfie.Managers;

public sealed class ToolManager(
    IUserAccessor users,
    IToolAccessor tools,
    IAvailabilityWindowAccessor windows,
    IReservationAccessor reservations,
    IToolPhotoAccessor photos,
    TimeProvider clock) : IToolManager
{
    public async Task<Tool> AddAsync(Guid ownerId, string name, string description, Category category, string? photoUrl, CancellationToken ct = default)
    {
        _ = await users.GetAsync(ownerId, ct) ?? throw new NotFoundException("Owner not found.");
        if (string.IsNullOrWhiteSpace(name)) throw new RuleViolationException("Tool name is required.");
        if (!Enum.IsDefined(category)) throw new RuleViolationException("Unknown Category.");

        var tool = new Tool(Guid.NewGuid(), ownerId, name.Trim(), description?.Trim() ?? "", category,
            string.IsNullOrWhiteSpace(photoUrl) ? null : photoUrl.Trim());
        await tools.SaveAsync(tool, ct);
        return tool;
    }

    public Task<IReadOnlyList<Tool>> ListByOwnerAsync(Guid ownerId, CancellationToken ct = default)
        => tools.ListByOwnerAsync(ownerId, ct);

    public async Task<IReadOnlyList<ToolListing>> ListVisibleAsync(Guid borrowerId, CancellationToken ct = default)
    {
        var borrower = await users.GetAsync(borrowerId, ct) ?? throw new NotFoundException("Borrower not found.");
        var owners = (await users.ListAsync(ct)).ToDictionary(u => u.Id);
        var thumbnails = (await photos.ListThumbnailsAsync(ct)).DistinctBy(p => p.ToolId).ToDictionary(p => p.ToolId, p => (Guid?)p.Id);

        var listings = new List<ToolListing>();
        foreach (var tool in await tools.ListAsync(ct))
        {
            if (tool.OwnerId == borrowerId) continue;                        // own Tools are not borrowable
            if (!owners.TryGetValue(tool.OwnerId, out var owner)) continue;  // orphaned Tool

            var distance = Radius.DistanceMiles(borrower.ResidenceLocation, owner.ResidenceLocation);
            if (distance <= Radius.Miles)
                listings.Add(new ToolListing(tool, owner.Name, Math.Round(distance, 1), thumbnails.TryGetValue(tool.Id, out var thumbnail) ? thumbnail : null));
        }

        return listings.OrderBy(l => l.DistanceMiles).ThenBy(l => l.Tool.Name).ToList();
    }

    public async Task DeleteAsync(Guid ownerId, Guid toolId, CancellationToken ct = default)
    {
        var tool = await tools.GetAsync(toolId, ct) ?? throw new NotFoundException("Tool not found.");
        if (tool.OwnerId != ownerId) throw new ForbiddenException("Only the Owner can delete this Tool.");

        var toolReservations = await reservations.ListByToolAsync(tool.Id, ct);
        var today = Today();
        if (toolReservations.Any(r => r.Status == ReservationStatus.Accepted && r.EndDate >= today))
            throw new RuleViolationException("This Tool has an Accepted Reservation that has not ended yet. Cancel it first.");

        foreach (var pending in toolReservations.Where(r => r.Status == ReservationStatus.Pending))
            await reservations.SaveAsync(pending with { Status = ReservationStatus.Declined }, ct);

        foreach (var window in await windows.ListByToolAsync(tool.Id, ct))
            await windows.DeleteAsync(window.Id, ct);

        foreach (var photo in await photos.ListByToolAsync(tool.Id, ct))
            await photos.DeleteAsync(photo.Id, ct: ct);

        await tools.RemoveAsync(tool.Id, ct);
    }

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
}
