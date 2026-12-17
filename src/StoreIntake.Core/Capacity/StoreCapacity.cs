using StoreIntake.Core.Carriers;
using StoreIntake.Core.Configuration;

namespace StoreIntake.Core.Capacity;

public sealed record StoreCapacity(string StoreId, DateOnly ShipDate, string TimeZone, ResolvedCapacity Capacity, CommittedLoad Committed, CapacityLimits Remaining, IReadOnlyList<CarrierWindow> CarrierWindows);
