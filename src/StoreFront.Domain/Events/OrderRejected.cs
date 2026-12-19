using StoreFront.Domain.Orders;

namespace StoreFront.Domain.Events;

public sealed record OrderRejected(string MessageId, string OrderId, int Version, string StoreId, string Carrier, DateOnly? ShipDate, int Items, DateTimeOffset DecidedAt, IReadOnlyList<ReasonCode> Reasons, IReadOnlyList<string> Details)
    : DecisionEvent(nameof(OrderRejected), MessageId, OrderId, Version, StoreId, Carrier, ShipDate, Items, DecidedAt);
