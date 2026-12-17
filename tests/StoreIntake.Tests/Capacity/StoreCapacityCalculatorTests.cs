using StoreIntake.Core.Capacity;
using StoreIntake.Core.Configuration;

namespace StoreIntake.Tests.Capacity;

public class StoreCapacityCalculatorTests
{
    private static readonly StoreConfig Store101 = TestData.CapacityConfig.FindStore("101")!;

    [Fact]
    public void Remaining_is_capacity_minus_committed_load()
    {
        var capacity = StoreCapacityCalculator.Calculate(TestData.CapacityConfig, Store101, new DateOnly(2026, 11, 23), new CommittedLoad(3, 10));

        capacity.Capacity.Limits.Should().Be(new CapacityLimits(3, 12));
        capacity.Remaining.Should().Be(new CapacityLimits(0, 2));
    }

    [Fact]
    public void Remaining_never_goes_below_zero()
    {
        var capacity = StoreCapacityCalculator.Calculate(TestData.CapacityConfig, Store101, new DateOnly(2026, 11, 23), new CommittedLoad(5, 20));

        capacity.Remaining.Should().Be(CapacityLimits.Zero);
    }

    [Fact]
    public void Every_carrier_assigned_to_the_store_gets_a_window()
    {
        var capacity = StoreCapacityCalculator.Calculate(TestData.CapacityConfig, Store101, new DateOnly(2026, 11, 23), CommittedLoad.Empty);

        capacity.CarrierWindows.Select(w => w.CarrierCode).Should().BeEquivalentTo("PARCEL", "LASTMILE");
    }
}
