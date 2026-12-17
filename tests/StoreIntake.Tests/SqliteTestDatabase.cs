using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using StoreIntake.Host.Persistence.Sqlite;

namespace StoreIntake.Tests;

// Each test gets its own database file under the temp folder, so tests stay independent and can run in parallel.
public static class SqliteTestDatabase
{
    public static string NewPath() => Path.Combine(Path.GetTempPath(), $"storeintake-{Guid.NewGuid():N}.db");

    public static SqliteIntakeStore CreateStore() => CreateStore(NewPath());

    public static SqliteIntakeStore CreateStore(string path)
    {
        var options = new DbContextOptionsBuilder<IntakeDbContext>().UseSqlite($"Data Source={path};Pooling=False").Options;
        var store = new SqliteIntakeStore(new PooledDbContextFactory<IntakeDbContext>(options));
        store.EnsureCreated();
        return store;
    }
}
