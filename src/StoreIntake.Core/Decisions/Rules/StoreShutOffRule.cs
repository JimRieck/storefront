using StoreIntake.Core.Capacity;

namespace StoreIntake.Core.Decisions.Rules;

public sealed class StoreShutOffRule : IDecisionRule
{
    public IEnumerable<ReasonCode> Evaluate(DecisionContext context)
    {
        if (context.Capacity.Source == CapacitySource.ShutOff)
        {
            yield return ReasonCode.StoreShutOff;
        }
    }
}
