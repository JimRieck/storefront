using StoreFront.Domain.Configuration;

namespace StoreFront.Domain.Capacity;

public static class CapacityResolver
{
    public static ResolvedCapacity Resolve(StoreConfig store, DateOnly date)
    {
        // Precedence: shut-off, then date override, then the latest base schedule on or before the date.
        var shutOff = store.ShutOffs.FirstOrDefault(s => s.Date == date);
        if (shutOff is not null)
        {
            return new ResolvedCapacity(0, 0, CapacitySource.ShutOff, shutOff.Reason);
        }

        var dateOverride = store.Overrides.FirstOrDefault(o => o.Date == date);
        if (dateOverride is not null)
        {
            return new ResolvedCapacity(dateOverride.MaxOrders, dateOverride.MaxItems, CapacitySource.Override, dateOverride.Reason);
        }

        var schedule = store.BaseSchedules
            .Where(s => s.EffectiveFrom <= date)
            .MaxBy(s => s.EffectiveFrom);
        if (schedule is null)
        {
            return new ResolvedCapacity(0, 0, CapacitySource.NoSchedule, null);
        }

        // A weekday missing from the schedule means the store is closed that day.
        return schedule.Days.TryGetValue(date.DayOfWeek, out var day)
            ? new ResolvedCapacity(day.MaxOrders, day.MaxItems, CapacitySource.Base, null)
            : new ResolvedCapacity(0, 0, CapacitySource.Base, null);
    }
}
