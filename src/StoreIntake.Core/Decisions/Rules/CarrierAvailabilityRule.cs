namespace StoreIntake.Core.Decisions.Rules;

public sealed class CarrierAvailabilityRule : IDecisionRule
{
    public IEnumerable<ReasonCode> Evaluate(DecisionContext context)
    {
        var assignedToStore = context.Store.Carriers.Contains(context.Order.Carrier);
        var blackedOut = context.Carrier?.BlackoutDates.Contains(context.Order.ShipDate) ?? false;

        if (context.Carrier is null || !assignedToStore || blackedOut)
        {
            yield return ReasonCode.CarrierUnavailable;
        }
    }
}
