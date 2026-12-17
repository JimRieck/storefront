using StoreIntake.Core.Capacity;

namespace StoreIntake.Core.Decisions.Rules;

public sealed class ItemCapacityRule : IDecisionRule
{
    public IEnumerable<ReasonCode> Evaluate(DecisionContext context)
    {
        // Zero capacity from a shut-off is reported as STORE_SHUT_OFF only.
        if (context.Capacity.Source != CapacitySource.ShutOff && context.LoadBefore.Items + context.Order.TotalItems > context.Capacity.Limits.MaxItems)
        {
            yield return ReasonCode.NoItemCapacity;
        }
    }
}
