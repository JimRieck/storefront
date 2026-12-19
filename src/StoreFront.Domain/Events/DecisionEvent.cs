namespace StoreFront.Domain.Events;

public abstract record DecisionEvent(string EventType, string MessageId, string OrderId, int Version, string StoreId, string Carrier, DateOnly? ShipDate, int Items, DateTimeOffset DecidedAt);
