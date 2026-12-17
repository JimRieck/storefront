using StoreIntake.Core.Capacity;
using StoreIntake.Core.Carriers;
using StoreIntake.Core.Configuration;
using StoreIntake.Core.Decisions.Rules;
using StoreIntake.Core.Messages;

namespace StoreIntake.Core.Decisions;

public sealed class DecisionEngine(IReadOnlyList<IDecisionRule> rules)
{
    public static readonly DecisionEngine Default = new([new StoreShutOffRule(), new CarrierAvailabilityRule(), new CutoffRule(), new OrderCapacityRule(), new ItemCapacityRule()]);

    public Decision Decide(CapacityConfig config, StoreConfig store, OrderPayload order, DateTimeOffset sentAt, CommittedLoad loadBefore)
    {
        var carrier = config.FindCarrier(order.Carrier);
        var window = carrier is null ? null : CarrierWindowCalculator.Calculate(store, carrier, order.ShipDate);
        var capacity = CapacityResolver.Resolve(store, order.ShipDate);
        var context = new DecisionContext(store, carrier, window, order, sentAt, capacity, loadBefore);

        // Every rule runs so the rejection lists every failing dimension, not just the first.
        var reasons = rules.SelectMany(rule => rule.Evaluate(context)).Distinct().ToList();
        return reasons.Count == 0 ? Decision.Accepted : new Decision(reasons);
    }
}
