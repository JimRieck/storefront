namespace StoreIntake.Core.Configuration;

public sealed record StoreConfig(string StoreId, string TimeZone, IReadOnlyList<string> Carriers, IReadOnlyList<BaseSchedule> BaseSchedules, IReadOnlyList<DateOverride> Overrides, IReadOnlyList<ShutOff> ShutOffs);
