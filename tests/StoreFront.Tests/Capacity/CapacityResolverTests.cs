using StoreFront.Domain.Capacity;
using StoreFront.Domain.Configuration;
using StoreFront.Infrastructure.Configuration;

namespace StoreFront.Tests.Capacity;

public sealed class CapacityResolverTests
{
    private static readonly CapacityConfig Config = TestConfig.Sample;

    [Theory]
    [InlineData("101", "2026-11-23", 3, 12, CapacitySource.Base)]      // Monday
    [InlineData("101", "2026-11-28", 2, 8, CapacitySource.Base)]       // Saturday
    [InlineData("101", "2026-11-29", 0, 0, CapacitySource.Base)]       // Sunday is closed in the schedule
    [InlineData("101", "2026-11-27", 5, 20, CapacitySource.Override)]  // Black Friday override
    [InlineData("245", "2026-11-24", 0, 0, CapacitySource.ShutOff)]    // shut-off beats the same-day override
    [InlineData("245", "2026-11-27", 10, 40, CapacitySource.Base)]     // old schedule still effective
    [InlineData("245", "2026-11-30", 4, 10, CapacitySource.Base)]      // new schedule applies on its effectiveFrom
    [InlineData("101", "2026-01-04", 0, 0, CapacitySource.NoSchedule)] // before any schedule
    public void Resolves_capacity_from_the_sample_config(
        string storeId, string date, int maxOrders, int maxItems, CapacitySource source)
    {
        Assert.True(Config.TryGetStore(storeId, out var store));

        var result = CapacityResolver.Resolve(store, DateOnly.Parse(date));

        Assert.Equal(maxOrders, result.MaxOrders);
        Assert.Equal(maxItems, result.MaxItems);
        Assert.Equal(source, result.Source);
    }

    [Fact]
    public void Shut_off_reports_its_reason()
    {
        Assert.True(Config.TryGetStore("245", out var store));

        var result = CapacityResolver.Resolve(store, new DateOnly(2026, 11, 24));

        Assert.Equal("Ice storm", result.Reason);
    }

    [Fact]
    public void Loader_reads_stores_and_carriers()
    {
        Assert.Equal(2, Config.Stores.Count);
        Assert.Equal(2, Config.Carriers.Count);

        Assert.True(Config.TryGetCarrier("PARCEL", out var parcel));
        Assert.Equal(new TimeOnly(12, 0), parcel.PickupWindow.Start);
        Assert.Equal(60, parcel.FulfillmentBufferMinutes);
        Assert.Equal(30, parcel.StagingBufferMinutes);
        Assert.Equal([new DateOnly(2026, 11, 26)], parcel.BlackoutDates);
    }

    [Fact]
    public void Loader_rejects_an_unknown_time_zone()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "stores": [{ "storeId": "1", "timeZone": "Mars/Olympus_Mons", "carriers": [],
                               "baseSchedules": [], "overrides": [], "shutOffs": [] }],
                  "carriers": []
                }
                """);

            var ex = Assert.Throws<InvalidDataException>(() => CapacityConfigLoader.Load(path));
            Assert.Contains("Mars/Olympus_Mons", ex.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Loader_rejects_a_store_that_lists_an_unknown_carrier()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, """
                {
                  "stores": [{ "storeId": "1", "timeZone": "America/Detroit", "carriers": ["GHOST"],
                               "baseSchedules": [], "overrides": [], "shutOffs": [] }],
                  "carriers": []
                }
                """);

            var ex = Assert.Throws<InvalidDataException>(() => CapacityConfigLoader.Load(path));
            Assert.Contains("GHOST", ex.Message);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
