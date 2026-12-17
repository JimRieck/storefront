using StoreIntake.Core.Decisions;

namespace StoreIntake.Core.Intake;

// EventId is the source messageId, so downstream consumers can dedupe redelivered events.
public sealed record DecisionEvent(string EventId, string EventType, string OrderId, int Version, string StoreId, string Carrier, DateOnly ShipDate, IReadOnlyList<ReasonCode> Reasons, DateTimeOffset DecidedAt)
{
    public const string OrderAccepted = nameof(OrderAccepted);
    public const string OrderRejected = nameof(OrderRejected);
}
