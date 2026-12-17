namespace StoreIntake.Core.Decisions.Rules;

public interface IDecisionRule
{
    IEnumerable<ReasonCode> Evaluate(DecisionContext context);
}
