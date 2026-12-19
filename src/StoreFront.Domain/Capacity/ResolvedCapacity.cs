namespace StoreFront.Domain.Capacity;

public sealed record ResolvedCapacity(int MaxOrders, int MaxItems, CapacitySource Source, string? Reason);
