using StoreIntake.Core.Carriers;
using StoreIntake.Core.Configuration;

namespace StoreIntake.Tests.Carriers;

public class CarrierWindowCalculatorTests
{
    private static readonly StoreConfig Store101 = TestData.CapacityConfig.FindStore("101")!;
    private static readonly StoreConfig Store245 = TestData.CapacityConfig.FindStore("245")!;
    private static readonly CarrierConfig Parcel = TestData.CapacityConfig.FindCarrier("PARCEL")!;
    private static readonly CarrierConfig LastMile = TestData.CapacityConfig.FindCarrier("LASTMILE")!;

    [Fact]
    public void Parcel_cutoff_and_staging_are_before_pickup_in_Detroit_time()
    {
        var window = CarrierWindowCalculator.Calculate(Store101, Parcel, new DateOnly(2026, 11, 23));

        Assert.Equal(new DateTimeOffset(2026, 11, 23, 11, 0, 0, TimeSpan.FromHours(-5)), window.Cutoff);
        Assert.Equal(new DateTimeOffset(2026, 11, 23, 11, 30, 0, TimeSpan.FromHours(-5)), window.StagingDeadline);
        Assert.Equal(new DateTimeOffset(2026, 11, 23, 16, 0, 0, TimeSpan.Zero), window.Cutoff.ToUniversalTime());
    }

    [Fact]
    public void Last_mile_uses_its_own_window_and_buffers()
    {
        var window = CarrierWindowCalculator.Calculate(Store101, LastMile, new DateOnly(2026, 11, 23));

        Assert.Equal(new DateTimeOffset(2026, 11, 23, 14, 0, 0, TimeSpan.FromHours(-5)), window.Cutoff);
        Assert.Equal(new DateTimeOffset(2026, 11, 23, 15, 30, 0, TimeSpan.FromHours(-5)), window.StagingDeadline);
    }

    [Fact]
    public void Chicago_store_uses_Central_time()
    {
        var window = CarrierWindowCalculator.Calculate(Store245, Parcel, new DateOnly(2026, 11, 25));

        // m-009 is sent at 16:30Z, which is before this cutoff of 17:00Z.
        Assert.Equal(new DateTimeOffset(2026, 11, 25, 17, 0, 0, TimeSpan.Zero), window.Cutoff.ToUniversalTime());
    }

    [Theory]
    [InlineData("2026-10-30", -4, "2026-10-30T15:00:00Z")]
    [InlineData("2026-11-02", -5, "2026-11-02T16:00:00Z")]
    public void Cutoff_follows_daylight_saving_time(string shipDate, int expectedOffsetHours, string expectedUtc)
    {
        var window = CarrierWindowCalculator.Calculate(Store101, Parcel, DateOnly.Parse(shipDate));

        // m-011 and m-012 are both sent at 15:30Z: past the EDT cutoff, before the EST cutoff.
        Assert.Equal(TimeSpan.FromHours(expectedOffsetHours), window.Cutoff.Offset);
        Assert.Equal(DateTimeOffset.Parse(expectedUtc), window.Cutoff);
    }

    [Fact]
    public void Buffer_can_move_the_cutoff_to_the_previous_day()
    {
        var earlyCarrier = Parcel with { PickupWindow = new PickupWindow(new TimeOnly(0, 30), new TimeOnly(2, 0)) };

        var window = CarrierWindowCalculator.Calculate(Store101, earlyCarrier, new DateOnly(2026, 11, 23));

        Assert.Equal(new DateTimeOffset(2026, 11, 22, 23, 30, 0, TimeSpan.FromHours(-5)), window.Cutoff);
    }
}
