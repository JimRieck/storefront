using System.Collections.Concurrent;
using StoreFront.Domain.Intake;
using StoreFront.Domain.Orders;

namespace StoreFront.Infrastructure.Persistence;

public sealed class InMemoryCapacityLedger : ICapacityLedger
{
    private readonly ConcurrentDictionary<CapacityKey, CommittedLoad> _loads = new();

    public CommittedLoad GetLoad(CapacityKey key) => _loads.GetValueOrDefault(key, CommittedLoad.Empty);

    public void Apply(CapacityKey key, int ordersDelta, int itemsDelta) =>
        _loads.AddOrUpdate(
            key,
            _ => new CommittedLoad(ordersDelta, itemsDelta),
            (_, load) => new CommittedLoad(load.Orders + ordersDelta, load.Items + itemsDelta));

    public IReadOnlyDictionary<CapacityKey, CommittedLoad> GetAll() => new Dictionary<CapacityKey, CommittedLoad>(_loads);
}
