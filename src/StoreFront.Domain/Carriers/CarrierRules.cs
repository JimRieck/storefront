using StoreFront.Domain.Configuration;

namespace StoreFront.Domain.Carriers;

public static class CarrierRules
{
    public static bool IsAssignedToStore(StoreConfig store, string carrierCode) =>
        store.Carriers.Contains(carrierCode, StringComparer.Ordinal);

    public static bool IsBlackedOut(CarrierConfig carrier, DateOnly shipDate) =>
        carrier.BlackoutDates.Contains(shipDate);

    // Staging deadline is informational only; it never causes a rejection.
    public static CarrierDeadlines ComputeDeadlines(StoreConfig store, CarrierConfig carrier, DateOnly shipDate)
    {
        var zone = StoreTimeZones.Get(store.TimeZone);
        var pickupStart = shipDate.ToDateTime(carrier.PickupWindow.Start, DateTimeKind.Unspecified);

        return new CarrierDeadlines(
            carrier.CarrierCode,
            ToLocal(zone, pickupStart.AddMinutes(-carrier.FulfillmentBufferMinutes)),
            ToLocal(zone, pickupStart.AddMinutes(-carrier.StagingBufferMinutes)));
    }

    // Sent exactly at the cutoff is still on time.
    public static bool IsPastCutoff(DateTimeOffset sentAt, CarrierDeadlines deadlines) => sentAt > deadlines.CutoffLocal;

    private static DateTimeOffset ToLocal(TimeZoneInfo zone, DateTime wallClock) =>
        new(wallClock, zone.GetUtcOffset(wallClock));
}
