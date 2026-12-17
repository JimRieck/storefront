using StoreIntake.Core.Capacity;
using StoreIntake.Core.Decisions;
using StoreIntake.Core.Intake;
using StoreIntake.Host.Persistence;
using static StoreIntake.Core.Decisions.ReasonCode;
using static StoreIntake.Core.Intake.IntakeOutcome;

namespace StoreIntake.Tests.Intake;

// Replays data/order-messages.json in arrival order and checks every outcome against the hand-traced table in the README.
public class GoldenReplayTests
{
    private static readonly (string MessageId, string OrderId, IntakeOutcome Outcome, ReasonCode[] Reasons)[] Expected =
    [
        ("m-001", "O-1001", Accepted, []),
        ("m-001", "O-1001", Duplicate, []),
        ("m-003", "O-1003", Accepted, []),
        ("m-004", "O-1003", Stale, []),
        ("m-005", "O-1004", Accepted, []),
        ("m-006", "O-1005", Rejected, [NoOrderCapacity]),
        ("m-007", "O-1006", Rejected, [PastCutoff]),
        ("m-008", "O-2001", Rejected, [StoreShutOff]),
        ("m-009", "O-2002", Accepted, []),
        ("m-010", "O-1007", Rejected, [CarrierUnavailable]),
        ("m-011", "O-0901", Rejected, [PastCutoff]),
        ("m-012", "O-0902", Accepted, []),
        ("m-013", "O-2003", Rejected, [NoItemCapacity]),
        ("m-014", "O-1008", Accepted, []),
        ("m-015", "O-9999", Invalid, [InvalidOrder]),
        ("m-016", "O-1009", Rejected, [NoOrderCapacity, NoItemCapacity]),
    ];

    private readonly InMemoryIntakeStore _store = new();

    private IReadOnlyList<IntakeResult> Replay()
    {
        var processor = new IntakeProcessor(TestData.CapacityConfig, DecisionEngine.Default, _store);
        return [.. TestData.OrderMessages.Select(processor.Process)];
    }

    [Fact]
    public void Every_message_has_the_expected_outcome_and_reason_codes()
    {
        var actual = Replay().Select(r => (r.MessageId, r.OrderId, r.Outcome, Reasons: r.Reasons.ToArray()));

        actual.Should().BeEquivalentTo(Expected, options => options.WithStrictOrdering());
    }

    [Fact]
    public void Committed_load_matches_the_accepted_orders()
    {
        Replay();

        _store.GetLoad("101", new DateOnly(2026, 11, 23)).Should().Be(new CommittedLoad(3, 10));
        _store.GetLoad("101", new DateOnly(2026, 11, 2)).Should().Be(new CommittedLoad(1, 1));
        _store.GetLoad("101", new DateOnly(2026, 11, 27)).Should().Be(new CommittedLoad(1, 15));
        _store.GetLoad("245", new DateOnly(2026, 11, 25)).Should().Be(new CommittedLoad(1, 1));
        _store.GetLoad("245", new DateOnly(2026, 11, 24)).Should().Be(CommittedLoad.Empty);
    }

    [Fact]
    public void One_decision_event_is_published_per_decided_message()
    {
        Replay();

        var events = _store.DecisionEvents();

        events.Should().HaveCount(14, "16 messages minus one duplicate and one stale version");
        events.Count(e => e.EventType == DecisionEvent.OrderAccepted).Should().Be(6);
        events.Select(e => e.EventId).Should().OnlyHaveUniqueItems();
    }
}
