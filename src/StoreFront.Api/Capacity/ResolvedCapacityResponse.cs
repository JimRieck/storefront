using StoreFront.Domain.Capacity;

namespace StoreFront.Api.Capacity;

public sealed record ResolvedCapacityResponse(int MaxOrders, int MaxItems, CapacitySource Source, string? Reason);
