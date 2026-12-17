using StoreIntake.Core.Configuration;

namespace StoreIntake.Core.Capacity;

public static class CapacityResolver
{
    public static ResolvedCapacity Resolve(StoreConfig store, DateOnly shipDate)
    {
        var shutOff = store.ShutOffs.FirstOrDefault(s => s.Date == shipDate);
        if (shutOff is not null)
        {
            return new ResolvedCapacity(CapacityLimits.Zero, CapacitySource.ShutOff, shutOff.Reason);
        }

        var dateOverride = store.Overrides.FirstOrDefault(o => o.Date == shipDate);
        if (dateOverride is not null)
        {
            return new ResolvedCapacity(new CapacityLimits(dateOverride.MaxOrders, dateOverride.MaxItems), CapacitySource.Override, dateOverride.Reason);
        }

        var schedule = store.BaseSchedules.Where(s => s.EffectiveFrom <= shipDate).MaxBy(s => s.EffectiveFrom);
        if (schedule is null)
        {
            return new ResolvedCapacity(CapacityLimits.Zero, CapacitySource.Base, "No base schedule in effect");
        }

        var limits = schedule.Days.GetValueOrDefault(shipDate.DayOfWeek, CapacityLimits.Zero);
        return new ResolvedCapacity(limits, CapacitySource.Base, null);
    }
}
