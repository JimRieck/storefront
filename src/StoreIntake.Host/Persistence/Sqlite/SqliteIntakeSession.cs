using StoreIntake.Core.Capacity;
using StoreIntake.Core.Intake;

namespace StoreIntake.Host.Persistence.Sqlite;

// Find() checks the change tracker first, so a session reads its own uncommitted writes.
public sealed class SqliteIntakeSession(IntakeDbContext db) : IIntakeSession
{
    public bool IsProcessed(string messageId) => db.ProcessedMessages.Find(messageId) is not null;

    public void MarkProcessed(IntakeResult result) => db.ProcessedMessages.Add(RowMapping.ToRow(result));

    public OrderRecord? FindOrder(string orderId) => db.Orders.Find(orderId) is { } row ? RowMapping.ToRecord(row) : null;

    public void SaveOrder(OrderRecord order)
    {
        var row = RowMapping.ToRow(order);
        if (db.Orders.Find(order.OrderId) is { } existing)
        {
            db.Entry(existing).CurrentValues.SetValues(row);
        }
        else
        {
            db.Orders.Add(row);
        }
    }

    public CommittedLoad GetLoad(string storeId, DateOnly shipDate) => RowMapping.ToLoad(db.CommittedLoads.Find(storeId, shipDate));

    public void SaveLoad(string storeId, DateOnly shipDate, CommittedLoad load)
    {
        if (db.CommittedLoads.Find(storeId, shipDate) is { } existing)
        {
            existing.Orders = load.Orders;
            existing.Items = load.Items;
        }
        else
        {
            db.CommittedLoads.Add(new CommittedLoadRow { StoreId = storeId, ShipDate = shipDate, Orders = load.Orders, Items = load.Items });
        }
    }

    public void AddDecisionEvent(DecisionEvent decisionEvent) => db.Outbox.Add(RowMapping.ToRow(decisionEvent));
}
