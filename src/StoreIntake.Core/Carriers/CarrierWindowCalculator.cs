using StoreIntake.Core.Configuration;

namespace StoreIntake.Core.Carriers;

public static class CarrierWindowCalculator
{
    public static CarrierWindow Calculate(StoreConfig store, CarrierConfig carrier, DateOnly shipDate)
    {
        var timeZone = TimeZoneInfo.FindSystemTimeZoneById(store.TimeZone);
        var pickupStart = shipDate.ToDateTime(carrier.PickupWindow.Start);

        var cutoff = ToStoreTime(pickupStart.AddMinutes(-carrier.FulfillmentBufferMinutes), timeZone);
        var stagingDeadline = ToStoreTime(pickupStart.AddMinutes(-carrier.StagingBufferMinutes), timeZone);

        return new CarrierWindow(carrier.CarrierCode, cutoff, stagingDeadline);
    }

    // Buffers are subtracted on the wall clock first, then the offset in effect at that local time is applied.
    private static DateTimeOffset ToStoreTime(DateTime localWallClock, TimeZoneInfo timeZone) => new(localWallClock, timeZone.GetUtcOffset(localWallClock));
}
