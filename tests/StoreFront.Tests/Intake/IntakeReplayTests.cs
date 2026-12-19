using StoreFront.Domain.Events;
using StoreFront.Domain.Intake;
using StoreFront.Domain.Orders;

namespace StoreFront.Tests.Intake;

public sealed class IntakeReplayTests
{
    private static readonly (string MessageId, IntakeOutcome Outcome, ReasonCode[] Reasons)[] Expected =
    [
        ("m-001", IntakeOutcome.Accepted, []),
        ("m-001", IntakeOutcome.Duplicate, []),
        ("m-003", IntakeOutcome.Accepted, []),
        ("m-004", IntakeOutcome.Stale, []),
        ("m-005", IntakeOutcome.Accepted, []),
        ("m-006", IntakeOutcome.Rejected, [ReasonCode.NoOrderCapacity]),
        ("m-007", IntakeOutcome.Rejected, [ReasonCode.PastCutoff]),
        ("m-008", IntakeOutcome.Rejected, [ReasonCode.StoreShutOff]),
        ("m-009", IntakeOutcome.Accepted, []),
        ("m-010", IntakeOutcome.Rejected, [ReasonCode.CarrierUnavailable]),
        ("m-011", IntakeOutcome.Rejected, [ReasonCode.PastCutoff]),
        ("m-012", IntakeOutcome.Accepted, []),
        ("m-013", IntakeOutcome.Rejected, [ReasonCode.NoItemCapacity]),
        ("m-014", IntakeOutcome.Accepted, []),
        ("m-015", IntakeOutcome.Rejected, [ReasonCode.InvalidMessage]),
        ("m-016", IntakeOutcome.Rejected, [ReasonCode.NoOrderCapacity, ReasonCode.NoItemCapacity]),
    ];

    [Fact]
    public async Task Every_sample_message_has_the_expected_outcome()
    {
        var run = await ReplayRun.ExecuteAsync();

        AssertOutcomes(run);
    }

    [Fact]
    public async Task Final_ledger_matches_the_accepted_orders()
    {
        var run = await ReplayRun.ExecuteAsync();

        var nonEmpty = run.Ledger.GetAll()
            .Where(kv => kv.Value != CommittedLoad.Empty)
            .ToDictionary(kv => kv.Key.ToString(), kv => kv.Value);

        nonEmpty.Should().BeEquivalentTo(new Dictionary<string, CommittedLoad>
        {
            ["101|2026-11-23"] = new(3, 10),
            ["101|2026-11-02"] = new(1, 1),
            ["101|2026-11-27"] = new(1, 15),
            ["245|2026-11-25"] = new(1, 1),
        });
    }

    [Fact]
    public async Task Publishes_one_event_per_decision_and_none_for_duplicates_or_stale()
    {
        var run = await ReplayRun.ExecuteAsync();

        run.Bus.Published.OfType<OrderAccepted>().Should().HaveCount(6);
        run.Bus.Published.OfType<OrderRejected>().Should().HaveCount(8);
        run.Bus.Published.Where(e => e.MessageId == "m-001").Should().ContainSingle();
        run.Bus.Published.Should().NotContain(e => e.MessageId == "m-004");
    }

    [Fact]
    public async Task Replay_is_deterministic()
    {
        for (var i = 0; i < 5; i++)
        {
            AssertOutcomes(await ReplayRun.ExecuteAsync());
        }
    }

    private static void AssertOutcomes(ReplayRun run)
    {
        var actual = run.Log.InArrivalOrder()
            .Select(e => (e.Message.MessageId, e.Result.Outcome, Reasons: e.Result.Decision?.Reasons.ToArray() ?? []))
            .ToList();

        actual.Should().HaveCount(Expected.Length);
        for (var i = 0; i < Expected.Length; i++)
        {
            actual[i].MessageId.Should().Be(Expected[i].MessageId, $"message #{i}");
            actual[i].Outcome.Should().Be(Expected[i].Outcome, $"{Expected[i].MessageId} outcome");
            actual[i].Reasons.Should().Equal(Expected[i].Reasons, $"{Expected[i].MessageId} reasons");
        }
    }
}
