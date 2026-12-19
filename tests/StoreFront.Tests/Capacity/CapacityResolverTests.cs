using StoreFront.Domain.Capacity;
using StoreFront.Infrastructure.Configuration;

namespace StoreFront.Tests.Capacity;

public sealed class CapacityResolverTests
{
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
        var result = CapacityResolver.Resolve(TestConfig.Store(storeId), DateOnly.Parse(date));

        result.MaxOrders.Should().Be(maxOrders);
        result.MaxItems.Should().Be(maxItems);
        result.Source.Should().Be(source);
    }

    [Fact]
    public void Shut_off_reports_its_reason()
    {
        var result = CapacityResolver.Resolve(TestConfig.Store("245"), new DateOnly(2026, 11, 24));

        result.Reason.Should().Be("Ice storm");
    }

    [Fact]
    public void Loader_reads_stores_and_carriers()
    {
        TestConfig.Sample.Stores.Should().HaveCount(2);
        TestConfig.Sample.Carriers.Should().HaveCount(2);

        var parcel = TestConfig.Carrier("PARCEL");
        parcel.PickupWindow.Start.Should().Be(new TimeOnly(12, 0));
        parcel.FulfillmentBufferMinutes.Should().Be(60);
        parcel.StagingBufferMinutes.Should().Be(30);
        parcel.BlackoutDates.Should().Equal(new DateOnly(2026, 11, 26));
    }

    [Fact]
    public void Loader_rejects_an_unknown_time_zone()
    {
        var path = WriteTempConfig("""
            {
              "stores": [{ "storeId": "1", "timeZone": "Mars/Olympus_Mons", "carriers": [],
                           "baseSchedules": [], "overrides": [], "shutOffs": [] }],
              "carriers": []
            }
            """);
        try
        {
            var act = () => CapacityConfigLoader.Load(path);

            act.Should().Throw<InvalidDataException>().WithMessage("*Mars/Olympus_Mons*");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Loader_rejects_a_store_that_lists_an_unknown_carrier()
    {
        var path = WriteTempConfig("""
            {
              "stores": [{ "storeId": "1", "timeZone": "America/Detroit", "carriers": ["GHOST"],
                           "baseSchedules": [], "overrides": [], "shutOffs": [] }],
              "carriers": []
            }
            """);
        try
        {
            var act = () => CapacityConfigLoader.Load(path);

            act.Should().Throw<InvalidDataException>().WithMessage("*GHOST*");
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string WriteTempConfig(string json)
    {
        var path = Path.GetTempFileName();
        File.WriteAllText(path, json);
        return path;
    }
}
