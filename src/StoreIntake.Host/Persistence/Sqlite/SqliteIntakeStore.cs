using Microsoft.EntityFrameworkCore;
using StoreIntake.Core.Capacity;
using StoreIntake.Core.Intake;
using StoreIntake.Host.Publishing;

namespace StoreIntake.Host.Persistence.Sqlite;

// SQLite allows one writer at a time, so transactions are serialized here instead of failing with SQLITE_BUSY.
public sealed class SqliteIntakeStore(IDbContextFactory<IntakeDbContext> contextFactory) : IIntakeStore, IIntakeQueries, IOutbox
{
    private readonly Lock _writeGate = new();

    public void EnsureCreated()
    {
        using var db = contextFactory.CreateDbContext();
        db.Database.EnsureCreated();
    }

    public T InTransaction<T>(Func<IIntakeSession, T> work)
    {
        lock (_writeGate)
        {
            using var db = contextFactory.CreateDbContext();
            using var transaction = db.Database.BeginTransaction();
            var result = work(new SqliteIntakeSession(db));
            db.SaveChanges();
            transaction.Commit();
            return result;
        }
    }

    public CommittedLoad GetLoad(string storeId, DateOnly shipDate)
    {
        using var db = contextFactory.CreateDbContext();
        return RowMapping.ToLoad(db.CommittedLoads.AsNoTracking().SingleOrDefault(l => l.StoreId == storeId && l.ShipDate == shipDate));
    }

    public OrderRecord? FindOrder(string orderId)
    {
        using var db = contextFactory.CreateDbContext();
        return db.Orders.AsNoTracking().SingleOrDefault(o => o.OrderId == orderId) is { } row ? RowMapping.ToRecord(row) : null;
    }

    public IReadOnlyList<DecisionEvent> DecisionEvents()
    {
        using var db = contextFactory.CreateDbContext();
        return [.. db.Outbox.AsNoTracking().OrderBy(e => e.Id).AsEnumerable().Select(RowMapping.ToEvent)];
    }

    public IReadOnlyList<DecisionEvent> TakeUnpublished(int maxCount)
    {
        using var db = contextFactory.CreateDbContext();
        return [.. db.Outbox.AsNoTracking().Where(e => e.PublishedAt == null).OrderBy(e => e.Id).Take(maxCount).AsEnumerable().Select(RowMapping.ToEvent)];
    }

    public void MarkPublished(IReadOnlyList<string> eventIds, DateTimeOffset publishedAt)
    {
        lock (_writeGate)
        {
            using var db = contextFactory.CreateDbContext();
            db.Outbox.Where(e => eventIds.Contains(e.EventId)).ExecuteUpdate(setters => setters.SetProperty(e => e.PublishedAt, publishedAt));
        }
    }
}
