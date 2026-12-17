using StoreIntake.Core.Carriers;
using StoreIntake.Core.Configuration;

namespace StoreIntake.Core.Capacity;

public static class StoreCapacityCalculator
{
    public static StoreCapacity Calculate(CapacityConfig config, StoreConfig store, DateOnly shipDate, CommittedLoad committed)
    {
        var capacity = CapacityResolver.Resolve(store, shipDate);
        var windows = store.Carriers.Select(config.FindCarrier).OfType<CarrierConfig>().Select(carrier => CarrierWindowCalculator.Calculate(store, carrier, shipDate)).ToList();
        return new StoreCapacity(store.StoreId, shipDate, store.TimeZone, capacity, committed, Remaining(capacity.Limits, committed), windows);
    }

    // An update can shrink capacity below what is already committed (for example a new override), so remaining never goes negative.
    private static CapacityLimits Remaining(CapacityLimits limits, CommittedLoad committed) => new(Math.Max(0, limits.MaxOrders - committed.Orders), Math.Max(0, limits.MaxItems - committed.Items));
}
