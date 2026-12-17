using StoreIntake.Core.Capacity;

namespace StoreIntake.Core.Decisions.Rules;

public sealed class OrderCapacityRule : IDecisionRule
{
    public IEnumerable<ReasonCode> Evaluate(DecisionContext context)
    {
        // Zero capacity from a shut-off is reported as STORE_SHUT_OFF only.
        if (context.Capacity.Source != CapacitySource.ShutOff && context.LoadBefore.Orders + 1 > context.Capacity.Limits.MaxOrders)
        {
            yield return ReasonCode.NoOrderCapacity;
        }
    }
}
