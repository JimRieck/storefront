namespace StoreFront.Domain.Events;

public sealed record OrderAccepted(string MessageId, string OrderId, int Version, string StoreId, string Carrier, DateOnly? ShipDate, int Items, DateTimeOffset DecidedAt)
    : DecisionEvent(nameof(OrderAccepted), MessageId, OrderId, Version, StoreId, Carrier, ShipDate, Items, DecidedAt);
