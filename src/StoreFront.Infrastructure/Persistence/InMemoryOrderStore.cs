using System.Collections.Concurrent;
using StoreFront.Domain.Intake;

namespace StoreFront.Infrastructure.Persistence;

public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<string, OrderRecord> _orders = new(StringComparer.Ordinal);

    public OrderRecord? Get(string orderId) => _orders.GetValueOrDefault(orderId);

    public void Save(OrderRecord record) => _orders[record.OrderId] = record;

    public IReadOnlyCollection<OrderRecord> GetAll() => _orders.Values.ToList();
}
