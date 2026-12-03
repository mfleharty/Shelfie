using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Managers;
using Shelfie.Contracts.Models;

namespace Shelfie.Managers;

public sealed class AvailabilityManager(
    IToolAccessor tools,
    IAvailabilityWindowAccessor windows,
    IReservationAccessor reservations,
    TimeProvider clock) : IAvailabilityManager
{
    public Task<IReadOnlyList<AvailabilityWindow>> ListAsync(Guid toolId, CancellationToken ct = default)
        => windows.ListByToolAsync(toolId, ct);

    public async Task<AvailabilityWindow> PublishAsync(Guid ownerId, Guid toolId, DateOnly start, DateOnly end, CancellationToken ct = default)
    {
        var tool = await RequireOwnedToolAsync(ownerId, toolId, ct);

        if (end < start) throw new RuleViolationException("A Window's end date cannot be before its start date.");
        if (start < Today()) throw new RuleViolationException("A Window cannot start in the past.");

        var existing = await windows.ListByToolAsync(tool.Id, ct);
        if (existing.Any(w => DateRange.Overlaps(w.StartDate, w.EndDate, start, end)))
            throw new RuleViolationException("Availability Windows for a Tool cannot overlap.");

        var window = new AvailabilityWindow(Guid.NewGuid(), tool.Id, start, end);
        await windows.SaveAsync(window, ct);
        return window;
    }

    public async Task RemoveAsync(Guid ownerId, Guid windowId, CancellationToken ct = default)
    {
        var window = await windows.GetAsync(windowId, ct) ?? throw new NotFoundException("Availability Window not found.");
        await RequireOwnedToolAsync(ownerId, window.ToolId, ct);

        var held = (await reservations.ListByToolAsync(window.ToolId, ct))
            .Any(r => r.Status == ReservationStatus.Accepted
                      && DateRange.Overlaps(window.StartDate, window.EndDate, r.StartDate, r.EndDate));
        if (held)
            throw new RuleViolationException("An Accepted Reservation lies inside this Window. Cancel it first.");

        await windows.DeleteAsync(windowId, ct);
    }

    private DateOnly Today() => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    private async Task<Tool> RequireOwnedToolAsync(Guid ownerId, Guid toolId, CancellationToken ct)
    {
        var tool = await tools.GetAsync(toolId, ct) ?? throw new NotFoundException("Tool not found.");
        if (tool.OwnerId != ownerId) throw new ForbiddenException("Only the Owner can manage this Tool's Availability Windows.");
        return tool;
    }
}
