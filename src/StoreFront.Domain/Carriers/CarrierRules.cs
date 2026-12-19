using StoreFront.Domain.Configuration;

namespace StoreFront.Domain.Carriers;

/// <summary>
/// A carrier's order cutoff and staging deadline for one store and ship date.
/// The local values carry the store's real UTC offset on that date, so DST is reflected.
/// </summary>
public sealed record CarrierDeadlines(string CarrierCode, DateTimeOffset CutoffLocal, DateTimeOffset StagingDeadlineLocal)
{
    public DateTimeOffset CutoffUtc => CutoffLocal.ToUniversalTime();

    public DateTimeOffset StagingDeadlineUtc => StagingDeadlineLocal.ToUniversalTime();
}

/// <summary>Carrier eligibility and timing rules.</summary>
public static class CarrierRules
{
    /// <summary>The carrier must be one of the carriers assigned to the store.</summary>
    public static bool IsAssignedToStore(StoreConfig store, string carrierCode) =>
        store.Carriers.Contains(carrierCode, StringComparer.Ordinal);

    /// <summary>The ship date must not be one of the carrier's blackout dates.</summary>
    public static bool IsBlackedOut(CarrierConfig carrier, DateOnly shipDate) =>
        carrier.BlackoutDates.Contains(shipDate);

    /// <summary>
    /// Computes deadlines in the store's local time on the ship date:
    /// cutoff = pickup window start - fulfillmentBufferMinutes;
    /// staging deadline = pickup window start - stagingBufferMinutes.
    /// The store's IANA time zone is used, so the offset is correct on either side of a DST change.
    /// Assumption: the staging deadline is informational (shown by the read API) and is never used to reject an order.
    /// </summary>
    public static CarrierDeadlines ComputeDeadlines(StoreConfig store, CarrierConfig carrier, DateOnly shipDate)
    {
        var zone = StoreTimeZones.Get(store.TimeZone);
        var pickupStart = shipDate.ToDateTime(carrier.PickupWindow.Start, DateTimeKind.Unspecified);

        return new CarrierDeadlines(
            carrier.CarrierCode,
            ToLocal(zone, pickupStart.AddMinutes(-carrier.FulfillmentBufferMinutes)),
            ToLocal(zone, pickupStart.AddMinutes(-carrier.StagingBufferMinutes)));
    }

    /// <summary>
    /// An order is past cutoff only when its sentAt is strictly after the cutoff; sent exactly at the cutoff is on time.
    /// sentAt is the message's own timestamp, used as "now" so results are deterministic.
    /// </summary>
    public static bool IsPastCutoff(DateTimeOffset sentAt, CarrierDeadlines deadlines) => sentAt > deadlines.CutoffLocal;

    // The offset is taken for each wall-clock time on its own, so it is right even on a DST change day.
    // Pickup windows are mid-day, so the 02:00 DST gap and overlap do not apply.
    private static DateTimeOffset ToLocal(TimeZoneInfo zone, DateTime wallClock) =>
        new(wallClock, zone.GetUtcOffset(wallClock));
}
