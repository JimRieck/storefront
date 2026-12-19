namespace StoreFront.Domain.Configuration;

public sealed record StoreConfig(
    string StoreId,
    string TimeZone,
    IReadOnlyList<string> Carriers,
    IReadOnlyList<BaseSchedule> BaseSchedules,
    IReadOnlyList<CapacityOverride> Overrides,
    IReadOnlyList<ShutOff> ShutOffs);
