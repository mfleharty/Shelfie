using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace Shelfie.API.Tests;

/// <summary>Hosts the API against a throwaway SQLite file, with demo seeding off so tests start empty.</summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"shelfie-api-test-{Guid.NewGuid():N}.db");

    public ApiFactory()
    {
        // Program.cs reads the connection string before the host is built, which is before WebApplicationFactory's
        // own settings apply. Environment variables are visible at that point, so use them. Every test in this
        // project uses the same settings apart from the file name, and TestParallelization.cs runs one test at a time.
        Environment.SetEnvironmentVariable("ConnectionStrings__Shelfie", $"Data Source={_dbPath}");
        Environment.SetEnvironmentVariable("Demo__Seed", "false");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
        => builder.UseEnvironment("Development"); // enables the demo clock endpoints

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        Environment.SetEnvironmentVariable("ConnectionStrings__Shelfie", null);
        Environment.SetEnvironmentVariable("Demo__Seed", null);
        SqliteConnection.ClearAllPools();
        foreach (var suffix in new[] { "", "-shm", "-wal" })
        {
            try { File.Delete(_dbPath + suffix); } catch (IOException) { /* best effort */ }
        }
    }
}
