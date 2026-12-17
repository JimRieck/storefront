namespace StoreIntake.Host.Publishing;

public sealed record DecisionMessage(string EventId, string EventType, string OrderId, int Version, string StoreId, string Carrier, DateOnly ShipDate, IReadOnlyList<string> ReasonCodes, DateTimeOffset DecidedAt);
