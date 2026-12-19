using StoreFront.Domain.Configuration;

namespace StoreFront.Domain.Capacity;

public enum CapacitySource
{
    Base,
    Override,
    ShutOff,
    NoSchedule,
}

public sealed record ResolvedCapacity(int MaxOrders, int MaxItems, CapacitySource Source, string? Reason);

/// <summary>Resolves a store's capacity for a ship date.</summary>
public static class CapacityResolver
{
    /// <summary>
    /// Resolves capacity for <paramref name="store"/> on <paramref name="date"/>, in this order:
    /// <list type="number">
    /// <item>A shut-off on the date gives 0/0 with source <see cref="CapacitySource.ShutOff"/> and the
    /// shut-off reason. It beats everything, including an override on the same date.</item>
    /// <item>An override for the date replaces the base values (source <see cref="CapacitySource.Override"/>).</item>
    /// <item>Otherwise the base schedule with the latest EffectiveFrom on or before the date supplies that
    /// weekday's values (source <see cref="CapacitySource.Base"/>). A weekday missing from the schedule is 0/0.</item>
    /// <item>If no base schedule is effective yet, the result is 0/0 with source <see cref="CapacitySource.NoSchedule"/>.</item>
    /// </list>
    /// </summary>
    public static ResolvedCapacity Resolve(StoreConfig store, DateOnly date)
    {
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

        return schedule.Days.TryGetValue(date.DayOfWeek, out var day)
            ? new ResolvedCapacity(day.MaxOrders, day.MaxItems, CapacitySource.Base, null)
            : new ResolvedCapacity(0, 0, CapacitySource.Base, null);
    }
}
