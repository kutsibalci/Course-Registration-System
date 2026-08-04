using KursKayitSistemi.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace KursKayitSistemi.Tests.Infrastructure;

/// <summary>
/// A throwaway SQLite database on disk, created by running the real migrations.
///
/// A file rather than the in-memory provider on purpose: the enrolment service relies on
/// transactions and <c>ExecuteUpdate</c>, neither of which the in-memory provider supports,
/// and a test that cannot exercise them would not be testing the thing that broke.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly string _path;

    public string ConnectionString { get; }

    public SqliteTestDatabase()
    {
        _path = Path.Combine(Path.GetTempPath(), $"kurskayit-test-{Guid.NewGuid():N}.db");

        // Default Timeout makes Microsoft.Data.Sqlite retry on SQLITE_BUSY instead of
        // failing the moment another writer holds the lock — needed by the concurrency test.
        ConnectionString = $"Data Source={_path};Default Timeout=30";

        using var ctx = CreateContext();
        ctx.Database.Migrate();

        // WAL lets readers proceed while a writer holds the lock.
        ctx.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
    }

    public AppDbContext CreateContext()
        => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(ConnectionString)
            .Options);

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        foreach (var file in new[] { _path, _path + "-wal", _path + "-shm" })
        {
            try { File.Delete(file); }
            catch (IOException) { /* the OS still has a handle; the temp folder will win eventually */ }
        }
    }
}
