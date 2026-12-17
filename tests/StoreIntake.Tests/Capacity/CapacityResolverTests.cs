using StoreIntake.Core.Capacity;
using StoreIntake.Core.Configuration;

namespace StoreIntake.Tests.Capacity;

public class CapacityResolverTests
{
    private static readonly StoreConfig Store101 = TestData.CapacityConfig.FindStore("101")!;
    private static readonly StoreConfig Store245 = TestData.CapacityConfig.FindStore("245")!;

    [Fact]
    public void Weekday_uses_the_base_schedule_for_that_day()
    {
        var capacity = CapacityResolver.Resolve(Store101, new DateOnly(2026, 11, 23));

        Assert.Equal(new ResolvedCapacity(new CapacityLimits(3, 12), CapacitySource.Base, null), capacity);
    }

    [Fact]
    public void Saturday_and_Sunday_use_their_own_base_limits()
    {
        Assert.Equal(new CapacityLimits(2, 8), CapacityResolver.Resolve(Store101, new DateOnly(2026, 11, 28)).Limits);
        Assert.Equal(CapacityLimits.Zero, CapacityResolver.Resolve(Store101, new DateOnly(2026, 11, 29)).Limits);
    }

    [Fact]
    public void Override_replaces_the_base_limits_for_its_date()
    {
        var capacity = CapacityResolver.Resolve(Store101, new DateOnly(2026, 11, 27));

        Assert.Equal(new ResolvedCapacity(new CapacityLimits(5, 20), CapacitySource.Override, "Black Friday staffing"), capacity);
    }

    [Fact]
    public void Shut_off_beats_an_override_on_the_same_date()
    {
        var capacity = CapacityResolver.Resolve(Store245, new DateOnly(2026, 11, 24));

        Assert.Equal(new ResolvedCapacity(CapacityLimits.Zero, CapacitySource.ShutOff, "Ice storm"), capacity);
    }

    [Theory]
    [InlineData("2026-11-28", 10, 40)]
    [InlineData("2026-11-30", 4, 10)]
    [InlineData("2026-12-01", 4, 10)]
    public void Latest_schedule_effective_on_or_before_the_date_applies(string date, int maxOrders, int maxItems)
    {
        var capacity = CapacityResolver.Resolve(Store245, DateOnly.Parse(date));

        Assert.Equal(new CapacityLimits(maxOrders, maxItems), capacity.Limits);
        Assert.Equal(CapacitySource.Base, capacity.Source);
    }

    [Fact]
    public void Date_before_any_schedule_has_zero_capacity()
    {
        var capacity = CapacityResolver.Resolve(Store101, new DateOnly(2026, 1, 4));

        Assert.Equal(CapacityLimits.Zero, capacity.Limits);
    }
}
