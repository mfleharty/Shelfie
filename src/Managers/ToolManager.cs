using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Managers;
using Shelfie.Contracts.Models;

namespace Shelfie.Managers;

public sealed class ToolManager(IUserAccessor users, IToolAccessor tools) : IToolManager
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

        var listings = new List<ToolListing>();
        foreach (var tool in await tools.ListAsync(ct))
        {
            if (tool.OwnerId == borrowerId) continue;                        // own Tools are not borrowable
            if (!owners.TryGetValue(tool.OwnerId, out var owner)) continue;  // orphaned Tool

            var distance = Radius.DistanceMiles(borrower.ResidenceLocation, owner.ResidenceLocation);
            if (distance <= Radius.Miles)
                listings.Add(new ToolListing(tool, owner.Name, Math.Round(distance, 1)));
        }

        return listings.OrderBy(l => l.DistanceMiles).ThenBy(l => l.Tool.Name).ToList();
    }
}
