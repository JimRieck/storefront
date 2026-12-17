using StoreIntake.Core.Capacity;
using StoreIntake.Core.Configuration;
using StoreIntake.Core.Decisions;
using StoreIntake.Core.Messages;

namespace StoreIntake.Tests.Decisions;

public class DecisionEngineTests
{
    private static readonly CapacityConfig Config = TestData.CapacityConfig;

    // Store 101 on Nov 23 after O-1001 (4 items), O-1003 v2 (5 items) and O-1004 (1 item) are accepted.
    private static readonly CommittedLoad Store101Nov23Full = new(3, 10);

    private static Decision Decide(OrderMessage message, CommittedLoad loadBefore) => DecisionEngine.Default.Decide(Config, Config.FindStore(message.Payload.StoreId)!, message.Payload, message.SentAt, loadBefore);

    [Fact]
    public void Order_within_capacity_and_before_cutoff_is_accepted()
    {
        Decide(TestData.Message("m-001"), CommittedLoad.Empty).IsAccepted.Should().BeTrue();
    }

    [Fact]
    public void Order_limit_reached_while_items_still_fit_rejects_on_orders_only()
    {
        var decision = Decide(TestData.Message("m-006"), Store101Nov23Full);

        decision.Reasons.Should().Equal(ReasonCode.NoOrderCapacity);
    }

    [Fact]
    public void Order_failing_both_limits_gets_both_codes_even_on_another_carrier()
    {
        var decision = Decide(TestData.Message("m-016"), Store101Nov23Full);

        decision.Reasons.Should().BeEquivalentTo([ReasonCode.NoOrderCapacity, ReasonCode.NoItemCapacity]);
    }

    [Fact]
    public void Order_sent_after_the_cutoff_is_past_cutoff()
    {
        Decide(TestData.Message("m-007"), CommittedLoad.Empty).Reasons.Should().Equal(ReasonCode.PastCutoff);
    }

    [Fact]
    public void Shut_off_store_rejects_with_store_shut_off_only()
    {
        Decide(TestData.Message("m-008"), CommittedLoad.Empty).Reasons.Should().Equal(ReasonCode.StoreShutOff);
    }

    [Fact]
    public void Carrier_blackout_date_makes_the_carrier_unavailable()
    {
        Decide(TestData.Message("m-010"), CommittedLoad.Empty).Reasons.Should().Equal(ReasonCode.CarrierUnavailable);
    }

    [Fact]
    public void Carrier_not_assigned_to_the_store_is_unavailable_with_no_cutoff_check()
    {
        var lastMileAt245 = TestData.Message("m-009") with { Payload = TestData.Message("m-009").Payload with { Carrier = "LASTMILE" } };

        Decide(lastMileAt245, CommittedLoad.Empty).Reasons.Should().Equal(ReasonCode.CarrierUnavailable);
    }

    [Fact]
    public void Unknown_carrier_is_unavailable()
    {
        var unknownCarrier = TestData.Message("m-001") with { Payload = TestData.Message("m-001").Payload with { Carrier = "DRONE" } };

        Decide(unknownCarrier, CommittedLoad.Empty).Reasons.Should().Equal(ReasonCode.CarrierUnavailable);
    }

    [Fact]
    public void Order_sent_exactly_at_the_cutoff_is_on_time_and_one_second_later_is_not()
    {
        var atCutoff = TestData.Message("m-001") with { SentAt = new DateTimeOffset(2026, 11, 23, 16, 0, 0, TimeSpan.Zero) };

        Decide(atCutoff, CommittedLoad.Empty).IsAccepted.Should().BeTrue();
        Decide(atCutoff with { SentAt = atCutoff.SentAt.AddSeconds(1) }, CommittedLoad.Empty).Reasons.Should().Equal(ReasonCode.PastCutoff);
    }

    [Fact]
    public void Too_many_items_for_the_new_schedule_is_no_item_capacity()
    {
        Decide(TestData.Message("m-013"), CommittedLoad.Empty).Reasons.Should().Equal(ReasonCode.NoItemCapacity);
    }

    [Fact]
    public void Override_capacity_lets_a_large_order_through()
    {
        Decide(TestData.Message("m-014"), CommittedLoad.Empty).IsAccepted.Should().BeTrue();
    }

    [Fact]
    public void Failures_in_different_dimensions_are_all_reported()
    {
        var lateAndFull = TestData.Message("m-016") with { SentAt = new DateTimeOffset(2026, 11, 23, 20, 0, 0, TimeSpan.Zero) };

        Decide(lateAndFull, Store101Nov23Full).Reasons.Should().BeEquivalentTo([ReasonCode.PastCutoff, ReasonCode.NoOrderCapacity, ReasonCode.NoItemCapacity]);
    }
}
