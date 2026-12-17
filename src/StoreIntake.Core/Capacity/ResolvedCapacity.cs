using StoreIntake.Core.Configuration;

namespace StoreIntake.Core.Capacity;

public sealed record ResolvedCapacity(CapacityLimits Limits, CapacitySource Source, string? Reason);
