namespace StoreIntake.Core.Configuration;

public sealed record BaseSchedule(DateOnly EffectiveFrom, IReadOnlyDictionary<DayOfWeek, CapacityLimits> Days);
