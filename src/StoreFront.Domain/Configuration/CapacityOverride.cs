namespace StoreFront.Domain.Configuration;

public sealed record CapacityOverride(DateOnly Date, int MaxOrders, int MaxItems, string? Reason);
