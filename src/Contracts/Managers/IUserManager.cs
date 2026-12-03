using Shelfie.Contracts.Models;

namespace Shelfie.Contracts.Managers;

public interface IUserManager
{
    Task<IReadOnlyList<User>> ListAsync(CancellationToken ct = default);
    Task<User?> GetAsync(Guid id, CancellationToken ct = default);

    /// <summary>Creates a User. The Residence must resolve to a real place.</summary>
    Task<User> RegisterAsync(string name, string email, string residenceAddress, CancellationToken ct = default);

    /// <summary>Changes a User's Residence. Existing Accepted Reservations stay valid.</summary>
    Task<User> ChangeResidenceAsync(Guid userId, string residenceAddress, CancellationToken ct = default);
}
