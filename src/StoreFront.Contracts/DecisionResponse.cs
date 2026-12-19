namespace StoreFront.Contracts;

public sealed record DecisionResponse(string MessageId, string OrderId, int Version, string StoreId, string Carrier, DateOnly? ShipDate, string Outcome, int Items, IReadOnlyList<string> Reasons, IReadOnlyList<string> Details, DateTimeOffset DecidedAt);
