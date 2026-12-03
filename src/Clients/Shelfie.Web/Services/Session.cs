using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Shelfie.Contracts.Models;

namespace Shelfie.Web.Services;

/// <summary>
/// The fake login for one browser tab. Remembers which User was picked (in session storage, so a
/// refresh keeps it). There is no password: demo only.
/// </summary>
public sealed class Session(ProtectedSessionStorage storage)
{
    private const string Key = "shelfie.user";
    private Task? _init;

    public User? User { get; private set; }
    public Guid? UserId => User?.Id;
    public bool IsSignedIn => User is not null;

    /// <summary>Raised when the signed-in User changes.</summary>
    public event Action? Changed;

    /// <summary>Restores the remembered User once. Safe to await from every page.</summary>
    public Task EnsureInitializedAsync() => _init ??= RestoreAsync();

    private async Task RestoreAsync()
    {
        try
        {
            var stored = await storage.GetAsync<User>(Key);
            if (stored.Success) User = stored.Value;
        }
        catch
        {
            // Unreadable or tampered storage: start signed out.
        }
    }

    public async Task SignInAsync(User user)
    {
        User = user;
        await storage.SetAsync(Key, user);
        Changed?.Invoke();
    }

    public async Task SignOutAsync()
    {
        User = null;
        await storage.DeleteAsync(Key);
        Changed?.Invoke();
    }

    /// <summary>Updates the remembered User after their details change (for example a new Residence).</summary>
    public async Task RefreshAsync(User user)
    {
        User = user;
        await storage.SetAsync(Key, user);
        Changed?.Invoke();
    }
}
