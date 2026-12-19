using System.Diagnostics.CodeAnalysis;

namespace StoreFront.Domain.Configuration;

/// <summary>Stores and carriers as defined in capacity-config.json.</summary>
public sealed record CapacityConfig(IReadOnlyList<StoreConfig> Stores, IReadOnlyList<CarrierConfig> Carriers)
{
    public bool TryGetStore(string storeId, [NotNullWhen(true)] out StoreConfig? store)
    {
        store = Stores.FirstOrDefault(s => s.StoreId == storeId);
        return store is not null;
    }

    public bool TryGetCarrier(string carrierCode, [NotNullWhen(true)] out CarrierConfig? carrier)
    {
        carrier = Carriers.FirstOrDefault(c => c.CarrierCode == carrierCode);
        return carrier is not null;
    }
}

/// <summary>A store. <see cref="TimeZone"/> is an IANA id, for example America/Detroit.</summary>
public sealed record StoreConfig(
    string StoreId,
    string TimeZone,
    IReadOnlyList<string> Carriers,
    IReadOnlyList<BaseSchedule> BaseSchedules,
    IReadOnlyList<CapacityOverride> Overrides,
    IReadOnlyList<ShutOff> ShutOffs);

/// <summary>Weekly capacity that applies from <see cref="EffectiveFrom"/> until a later schedule takes over.</summary>
public sealed record BaseSchedule(DateOnly EffectiveFrom, IReadOnlyDictionary<DayOfWeek, DayCapacity> Days);

/// <summary>Capacity for one day. Items is the sum of order line quantities.</summary>
public sealed record DayCapacity(int MaxOrders, int MaxItems);

/// <summary>Replaces the base schedule values for a single date.</summary>
public sealed record CapacityOverride(DateOnly Date, int MaxOrders, int MaxItems, string? Reason);

/// <summary>Sets capacity to zero for a date; takes precedence over everything else.</summary>
public sealed record ShutOff(DateOnly Date, string? Reason);

public sealed record PickupWindow(TimeOnly Start, TimeOnly End);

public sealed record CarrierConfig(
    string CarrierCode,
    PickupWindow PickupWindow,
    int FulfillmentBufferMinutes,
    int StagingBufferMinutes,
    IReadOnlyList<DateOnly> BlackoutDates);
