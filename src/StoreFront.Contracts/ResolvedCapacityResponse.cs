namespace StoreFront.Contracts;

public sealed record ResolvedCapacityResponse(int MaxOrders, int MaxItems, string Source, string? Reason);
