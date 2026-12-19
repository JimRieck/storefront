using StoreFront.Domain.Orders;
using static StoreFront.Tests.Orders.OrderBuilder;

namespace StoreFront.Tests.Orders;

public sealed class DecisionEngineTests
{
    [Theory]
    [InlineData("101", "PARCEL", "2026-11-23", 4, "2026-11-22T14:00:00Z")]  // m-001
    [InlineData("245", "PARCEL", "2026-11-25", 1, "2026-11-25T16:30:00Z")]  // m-009: Chicago cutoff is 17:00Z
    [InlineData("101", "PARCEL", "2026-11-02", 1, "2026-11-02T15:30:00Z")]  // m-012: EST cutoff is 16:00Z
    [InlineData("101", "PARCEL", "2026-11-27", 15, "2026-11-26T15:00:00Z")] // m-014: Black Friday override allows 20 items
    public void Accepts_on_an_empty_load(string storeId, string carrier, string shipDate, int qty, string sentAt)
    {
        var decision = Decide(Order(storeId, carrier, shipDate, qty, sentAt), CommittedLoad.Empty);

        decision.Accepted.Should().BeTrue();
        decision.Reasons.Should().BeEmpty();
        decision.Details.Should().BeEmpty();
    }

    [Theory]
    [InlineData("101", "PARCEL", "2026-11-24", 1, "2026-11-24T16:30:00Z", ReasonCode.PastCutoff)]           // m-007
    [InlineData("245", "PARCEL", "2026-11-24", 2, "2026-11-23T20:00:00Z", ReasonCode.StoreShutOff)]         // m-008: shut-off beats override
    [InlineData("101", "PARCEL", "2026-11-26", 1, "2026-11-25T13:00:00Z", ReasonCode.CarrierUnavailable)]   // m-010: PARCEL blackout
    [InlineData("101", "PARCEL", "2026-10-30", 1, "2026-10-30T15:30:00Z", ReasonCode.PastCutoff)]           // m-011: EDT cutoff is 15:00Z
    [InlineData("245", "PARCEL", "2026-11-30", 12, "2026-11-29T15:00:00Z", ReasonCode.NoItemCapacity)]      // m-013: new schedule allows 10
    [InlineData("101", "DRONE", "2026-11-23", 1, "2026-11-22T14:00:00Z", ReasonCode.CarrierUnavailable)]    // carrier not configured
    [InlineData("245", "LASTMILE", "2026-11-25", 1, "2026-11-24T12:00:00Z", ReasonCode.CarrierUnavailable)] // not assigned to 245
    public void Rejects_with_a_single_reason(
        string storeId, string carrier, string shipDate, int qty, string sentAt, ReasonCode reason)
    {
        var decision = Decide(Order(storeId, carrier, shipDate, qty, sentAt), CommittedLoad.Empty);

        decision.Accepted.Should().BeFalse();
        decision.Reasons.Should().Equal(reason);
        decision.Details.Should().HaveCount(1);
    }

    [Fact]
    public void M006_is_rejected_when_the_order_slots_are_taken()
    {
        var decision = Decide(Order("101", "PARCEL", "2026-11-23", 1, "2026-11-22T15:00:00Z"), new CommittedLoad(3, 10));

        decision.Reasons.Should().Equal(ReasonCode.NoOrderCapacity);
        decision.Details.Should().Equal("orders 3/3 committed");
    }

    [Fact]
    public void M016_is_rejected_for_orders_and_items()
    {
        var decision = Decide(Order("101", "LASTMILE", "2026-11-23", 4, "2026-11-22T17:00:00Z"), new CommittedLoad(3, 10));

        decision.Reasons.Should().Equal(ReasonCode.NoOrderCapacity, ReasonCode.NoItemCapacity);
    }

    [Fact]
    public void Accepts_an_order_that_exactly_fills_both_limits()
    {
        var decision = Decide(Order("101", "PARCEL", "2026-11-23", 4, "2026-11-22T15:00:00Z"), new CommittedLoad(2, 8));

        decision.Accepted.Should().BeTrue();
    }

    [Fact]
    public void Lists_every_failing_dimension_in_enum_order()
    {
        // Blacked-out carrier, sent after that day's 11:00 EST cutoff, and the day is already full.
        var decision = Decide(Order("101", "PARCEL", "2026-11-26", 1, "2026-11-26T18:00:00Z"), new CommittedLoad(3, 12));

        decision.Reasons.Should().Equal(
            ReasonCode.NoOrderCapacity,
            ReasonCode.NoItemCapacity,
            ReasonCode.CarrierUnavailable,
            ReasonCode.PastCutoff);
        decision.Details.Should().HaveCount(4);
        decision.Details[2].Should().Be("carrier PARCEL is blacked out on 11/26/2026");
        decision.Details[3].Should().Be("cutoff 11/26/2026 11:00 -05:00, sent 11/26/2026 13:00 -05:00");
    }

    [Fact]
    public void M008_shut_off_detail_shows_the_date_and_reason()
    {
        var decision = Decide(Order("245", "PARCEL", "2026-11-24", 2, "2026-11-23T20:00:00Z"), CommittedLoad.Empty);

        decision.Details.Should().Equal("store 245 shut off on 11/24/2026: Ice storm");
    }

    [Fact]
    public void M015_is_an_invalid_message_with_a_detail_per_problem()
    {
        var decision = Decide(Order("999", "PARCEL", "2026-11-23", 0, "2026-11-22T16:00:00Z", sku: "100-999"), CommittedLoad.Empty);

        decision.Accepted.Should().BeFalse();
        decision.Reasons.Should().Equal(ReasonCode.InvalidMessage);
        decision.Details.Should().HaveCount(2);
        decision.Details.Should().Contain(d => d.Contains("unknown store '999'"));
        decision.Details.Should().Contain(d => d.Contains("qty 0"));
    }

    [Fact]
    public void Validator_flags_missing_order_id_lines_and_sku()
    {
        var noLines = Order("101", "PARCEL", "2026-11-23", 1, "2026-11-22T14:00:00Z", orderId: " ") with { Lines = [] };
        var blankSku = Order("101", "PARCEL", "2026-11-23", 1, "2026-11-22T14:00:00Z", sku: "");

        OrderValidator.Validate(noLines, TestConfig.Sample).Should().BeEquivalentTo("orderId is required", "order has no lines");
        OrderValidator.Validate(blankSku, TestConfig.Sample).Should().ContainSingle().Which.Should().Contain("no sku");
    }

    private static OrderDecision Decide(OrderRequest order, CommittedLoad load) =>
        DecisionEngine.Decide(order, TestConfig.Sample, load);
}
