using Shelfie.Contracts.Accessors;
using Shelfie.Contracts.Exceptions;
using Shelfie.Contracts.Managers;
using Shelfie.Contracts.Models;

namespace Shelfie.Managers;

public sealed class UserManager(IUserAccessor users, IGeocoder geocoder) : IUserManager
{
    public Task<IReadOnlyList<User>> ListAsync(CancellationToken ct = default) => users.ListAsync(ct);

    public Task<User?> GetAsync(Guid id, CancellationToken ct = default) => users.GetAsync(id, ct);

    public async Task<User> RegisterAsync(string name, string email, string residenceAddress, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new RuleViolationException("Name is required.");
        if (string.IsNullOrWhiteSpace(email)) throw new RuleViolationException("Email is required.");

        var location = await ResolveResidenceAsync(residenceAddress, ct);
        var user = new User(Guid.NewGuid(), name.Trim(), email.Trim(), residenceAddress.Trim(), location);
        await users.SaveAsync(user, ct);
        return user;
    }

    public async Task<User> ChangeResidenceAsync(Guid userId, string residenceAddress, CancellationToken ct = default)
    {
        var user = await users.GetAsync(userId, ct) ?? throw new NotFoundException("User not found.");
        var location = await ResolveResidenceAsync(residenceAddress, ct);

        // Tools are located at their Owner's Residence, so they move with the Owner automatically.
        // Existing Accepted Reservations stay valid; only new browsing and requests use the new Residence.
        var updated = user with { ResidenceAddress = residenceAddress.Trim(), ResidenceLocation = location };
        await users.SaveAsync(updated, ct);
        return updated;
    }

    private async Task<GeoLocation> ResolveResidenceAsync(string address, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(address)) throw new RuleViolationException("Residence address is required.");
        return await geocoder.GeocodeAsync(address, ct)
               ?? throw new RuleViolationException("That address could not be resolved to a real place.");
    }
}
