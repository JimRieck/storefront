namespace StoreIntake.Core.Decisions.Rules;

public sealed class CutoffRule : IDecisionRule
{
    public IEnumerable<ReasonCode> Evaluate(DecisionContext context)
    {
        // Sent exactly at the cutoff is on time. An unknown carrier has no window, so there is no cutoff to miss.
        if (context.Window is not null && context.SentAt > context.Window.Cutoff)
        {
            yield return ReasonCode.PastCutoff;
        }
    }
}
