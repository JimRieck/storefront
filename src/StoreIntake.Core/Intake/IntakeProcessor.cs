using StoreIntake.Core.Configuration;
using StoreIntake.Core.Decisions;
using StoreIntake.Core.Messages;

namespace StoreIntake.Core.Intake;

public sealed class IntakeProcessor(CapacityConfig config, DecisionEngine engine, IIntakeStore store)
{
    public IntakeResult Process(OrderMessage message) => store.InTransaction(session => Process(message, session));

    private IntakeResult Process(OrderMessage message, IIntakeSession session)
    {
        if (session.IsProcessed(message.MessageId))
        {
            return Result(message, IntakeOutcome.Duplicate);
        }

        var problems = MessageValidator.Validate(message, config);
        if (problems.Count > 0)
        {
            return Finish(session, message, Result(message, IntakeOutcome.Invalid, [ReasonCode.InvalidOrder], string.Join("; ", problems)));
        }

        // Each payload is the full order, so the highest version wins whatever order messages arrive in.
        var existing = session.FindOrder(message.OrderId);
        if (existing is not null && message.Version <= existing.Version)
        {
            var stale = Result(message, IntakeOutcome.Stale, detail: $"Version {existing.Version} already applied");
            session.MarkProcessed(stale);
            return stale;
        }

        if (existing is { IsAccepted: true })
        {
            ReleaseLoad(session, existing.Payload);
        }

        var order = message.Payload;
        var loadBefore = session.GetLoad(order.StoreId, order.ShipDate);
        var decision = engine.Decide(config, config.FindStore(order.StoreId)!, order, message.SentAt, loadBefore);

        if (decision.IsAccepted)
        {
            session.SaveLoad(order.StoreId, order.ShipDate, loadBefore.Add(order.TotalItems));
        }

        session.SaveOrder(new OrderRecord(message.OrderId, message.Version, order, decision.Reasons, message.MessageId));
        var outcome = decision.IsAccepted ? IntakeOutcome.Accepted : IntakeOutcome.Rejected;
        return Finish(session, message, Result(message, outcome, decision.Reasons));
    }

    private static void ReleaseLoad(IIntakeSession session, OrderPayload previous)
    {
        var load = session.GetLoad(previous.StoreId, previous.ShipDate);
        session.SaveLoad(previous.StoreId, previous.ShipDate, load.Remove(previous.TotalItems));
    }

    private static IntakeResult Finish(IIntakeSession session, OrderMessage message, IntakeResult result)
    {
        var eventType = result.Outcome == IntakeOutcome.Accepted ? DecisionEvent.OrderAccepted : DecisionEvent.OrderRejected;
        var payload = message.Payload;
        session.AddDecisionEvent(new DecisionEvent(message.MessageId, eventType, message.OrderId, message.Version, payload.StoreId, payload.Carrier, payload.ShipDate, result.Reasons, message.SentAt));
        session.MarkProcessed(result);
        return result;
    }

    private static IntakeResult Result(OrderMessage message, IntakeOutcome outcome, IReadOnlyList<ReasonCode>? reasons = null, string? detail = null) => new(message.MessageId, message.OrderId, message.Version, outcome, reasons ?? [], detail);
}
