using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Shelfie.Accessors;

namespace Shelfie.Accessors.Tests;

/// <summary>Runs each test class instance against its own throwaway SQLite file, through the public registration.</summary>
public abstract class AccessorTestBase : IAsyncLifetime
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"shelfie-test-{Guid.NewGuid():N}.db");
    private ServiceProvider _provider = null!;
    private IServiceScope _scope = null!;

    protected IServiceProvider Services => _scope.ServiceProvider;

    public async Task InitializeAsync()
    {
        _provider = new ServiceCollection()
            .AddShelfieAccessors($"Data Source={_dbPath}")
            .BuildServiceProvider();
        await _provider.EnsureShelfieDatabaseAsync();
        _scope = _provider.CreateScope();
    }

    public async Task DisposeAsync()
    {
        _scope.Dispose();
        await _provider.DisposeAsync();
        SqliteConnection.ClearAllPools(); // release the file lock so it can be deleted
        foreach (var suffix in new[] { "", "-shm", "-wal" })
        {
            try { File.Delete(_dbPath + suffix); } catch (IOException) { /* best effort */ }
        }
    }
}
