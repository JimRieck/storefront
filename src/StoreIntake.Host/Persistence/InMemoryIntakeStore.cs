using StoreIntake.Core.Capacity;
using StoreIntake.Core.Intake;

namespace StoreIntake.Host.Persistence;

// One lock makes each transaction atomic and isolated; writes are staged and applied only when the work succeeds.
public sealed class InMemoryIntakeStore : IIntakeStore, IIntakeQueries
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, IntakeResult> _processed = [];
    private readonly Dictionary<string, OrderRecord> _orders = [];
    private readonly Dictionary<(string StoreId, DateOnly ShipDate), CommittedLoad> _loads = [];
    private readonly List<DecisionEvent> _events = [];

    public T InTransaction<T>(Func<IIntakeSession, T> work)
    {
        lock (_gate)
        {
            var session = new Session(this);
            var result = work(session);
            session.Commit();
            return result;
        }
    }

    public CommittedLoad GetLoad(string storeId, DateOnly shipDate)
    {
        lock (_gate)
        {
            return _loads.GetValueOrDefault((storeId, shipDate), CommittedLoad.Empty);
        }
    }

    public OrderRecord? FindOrder(string orderId)
    {
        lock (_gate)
        {
            return _orders.GetValueOrDefault(orderId);
        }
    }

    public IReadOnlyList<DecisionEvent> DecisionEvents()
    {
        lock (_gate)
        {
            return [.. _events];
        }
    }

    private sealed class Session(InMemoryIntakeStore store) : IIntakeSession
    {
        private readonly Dictionary<string, IntakeResult> _processed = [];
        private readonly Dictionary<string, OrderRecord> _orders = [];
        private readonly Dictionary<(string, DateOnly), CommittedLoad> _loads = [];
        private readonly List<DecisionEvent> _events = [];

        public bool IsProcessed(string messageId) => _processed.ContainsKey(messageId) || store._processed.ContainsKey(messageId);

        public void MarkProcessed(IntakeResult result) => _processed[result.MessageId] = result;

        public OrderRecord? FindOrder(string orderId) => _orders.GetValueOrDefault(orderId) ?? store._orders.GetValueOrDefault(orderId);

        public void SaveOrder(OrderRecord order) => _orders[order.OrderId] = order;

        public CommittedLoad GetLoad(string storeId, DateOnly shipDate) => _loads.TryGetValue((storeId, shipDate), out var staged) ? staged : store._loads.GetValueOrDefault((storeId, shipDate), CommittedLoad.Empty);

        public void SaveLoad(string storeId, DateOnly shipDate, CommittedLoad load) => _loads[(storeId, shipDate)] = load;

        public void AddDecisionEvent(DecisionEvent decisionEvent) => _events.Add(decisionEvent);

        public void Commit()
        {
            foreach (var (key, value) in _processed) store._processed[key] = value;
            foreach (var (key, value) in _orders) store._orders[key] = value;
            foreach (var (key, value) in _loads) store._loads[key] = value;
            store._events.AddRange(_events);
        }
    }
}
