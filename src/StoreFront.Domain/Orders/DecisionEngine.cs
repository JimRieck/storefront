using StoreFront.Domain.Capacity;
using StoreFront.Domain.Carriers;
using StoreFront.Domain.Configuration;

namespace StoreFront.Domain.Orders;

public static class DecisionEngine
{
    private const string LocalFormat = "yyyy-MM-dd'T'HH:mmzzz";

    public static OrderDecision Decide(OrderRequest order, CapacityConfig config, CommittedLoad load)
    {
        var errors = OrderValidator.Validate(order, config);
        if (errors.Count > 0)
        {
            return OrderDecision.Reject([ReasonCode.InvalidMessage], errors);
        }

        if (!config.TryGetStore(order.StoreId, out var store))
        {
            throw new InvalidOperationException($"Store {order.StoreId} passed validation but is not configured.");
        }

        config.TryGetCarrier(order.CarrierCode, out var carrier);
        var failures = new List<(ReasonCode Code, string Detail)>();

        // Every dimension is checked and reported; nothing short-circuits after validation.
        var capacity = CapacityResolver.Resolve(store, order.ShipDate);
        if (capacity.Source == CapacitySource.ShutOff)
        {
            // A shut-off already means zero capacity, so the capacity codes would only repeat it.
            failures.Add((ReasonCode.StoreShutOff, $"store {store.StoreId} shut off on {order.ShipDate:yyyy-MM-dd}: {capacity.Reason}"));
        }

        var carrierProblem = carrier is null ? $"carrier {order.CarrierCode} is not configured"
            : !CarrierRules.IsAssignedToStore(store, carrier.CarrierCode) ? $"carrier {carrier.CarrierCode} is not assigned to store {store.StoreId}"
            : CarrierRules.IsBlackedOut(carrier, order.ShipDate) ? $"carrier {carrier.CarrierCode} is blacked out on {order.ShipDate:yyyy-MM-dd}"
            : null;
        if (carrierProblem is not null)
        {
            failures.Add((ReasonCode.CarrierUnavailable, carrierProblem));
        }

        if (carrier is not null)
        {
            var deadlines = CarrierRules.ComputeDeadlines(store, carrier, order.ShipDate);
            if (CarrierRules.IsPastCutoff(order.SentAt, deadlines))
            {
                var sentLocal = order.SentAt.ToOffset(deadlines.CutoffLocal.Offset);
                failures.Add((ReasonCode.PastCutoff,
                    $"cutoff {deadlines.CutoffLocal.ToString(LocalFormat)}, sent {sentLocal.ToString(LocalFormat)}"));
            }
        }

        if (capacity.Source != CapacitySource.ShutOff)
        {
            if (load.Orders + 1 > capacity.MaxOrders)
            {
                failures.Add((ReasonCode.NoOrderCapacity, $"orders {load.Orders}/{capacity.MaxOrders} committed"));
            }

            if (load.Items + order.TotalItems > capacity.MaxItems)
            {
                failures.Add((ReasonCode.NoItemCapacity,
                    $"items {load.Items}/{capacity.MaxItems} committed, order needs {order.TotalItems}"));
            }
        }

        if (failures.Count == 0)
        {
            return OrderDecision.Accept();
        }

        var ordered = failures.OrderBy(f => f.Code).ToList();
        return OrderDecision.Reject(ordered.Select(f => f.Code).ToList(), ordered.Select(f => f.Detail).ToList());
    }
}
