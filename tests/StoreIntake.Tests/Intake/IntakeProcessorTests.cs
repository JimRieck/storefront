using StoreIntake.Core.Capacity;
using StoreIntake.Core.Decisions;
using StoreIntake.Core.Intake;
using StoreIntake.Core.Messages;

namespace StoreIntake.Tests.Intake;

// The same behavior is checked against every IIntakeStore implementation.
public abstract class IntakeProcessorTests<TStore> where TStore : IIntakeStore, IIntakeQueries
{
    private static readonly DateOnly Nov23 = new(2026, 11, 23);

    private readonly TStore _store;
    private readonly IntakeProcessor _processor;

    protected IntakeProcessorTests(TStore store)
    {
        _store = store;
        _processor = new IntakeProcessor(TestData.CapacityConfig, DecisionEngine.Default, _store);
    }

    private IntakeResult Process(string messageId) => _processor.Process(TestData.Message(messageId));

    [Fact]
    public void Accepted_order_commits_its_load_and_publishes_order_accepted()
    {
        Process("m-001").Outcome.Should().Be(IntakeOutcome.Accepted);

        _store.GetLoad("101", Nov23).Should().Be(new CommittedLoad(1, 4));
        _store.DecisionEvents().Should().ContainSingle().Which.EventType.Should().Be(DecisionEvent.OrderAccepted);
    }

    [Fact]
    public void Duplicate_delivery_is_ignored_and_load_is_counted_once()
    {
        Process("m-001");

        Process("m-001").Outcome.Should().Be(IntakeOutcome.Duplicate);

        _store.GetLoad("101", Nov23).Should().Be(new CommittedLoad(1, 4));
        _store.DecisionEvents().Should().ContainSingle();
    }

    [Fact]
    public void Update_arriving_before_its_create_is_applied_and_the_late_create_is_stale()
    {
        Process("m-003").Outcome.Should().Be(IntakeOutcome.Accepted);
        Process("m-004").Outcome.Should().Be(IntakeOutcome.Stale);

        _store.FindOrder("O-1003")!.Version.Should().Be(2);
        _store.GetLoad("101", Nov23).Should().Be(new CommittedLoad(1, 5));
    }

    [Fact]
    public void Update_to_an_accepted_order_replaces_its_load_instead_of_adding_to_it()
    {
        Process("m-004");

        Process("m-003");

        _store.GetLoad("101", Nov23).Should().Be(new CommittedLoad(1, 5));
    }

    [Fact]
    public void Update_that_no_longer_fits_is_rejected_and_releases_the_old_load()
    {
        Process("m-001");
        var tooBig = TestData.Message("m-001") with { MessageId = "m-001-v2", Version = 2, Payload = TestData.Message("m-001").Payload with { Items = [new OrderLine("100-200", 13)] } };

        _processor.Process(tooBig).Reasons.Should().Equal(ReasonCode.NoItemCapacity);

        _store.GetLoad("101", Nov23).Should().Be(CommittedLoad.Empty);
        _store.FindOrder("O-1001")!.IsAccepted.Should().BeFalse();
    }

    [Fact]
    public void Rejected_order_commits_no_load_and_publishes_order_rejected_with_reasons()
    {
        Process("m-007").Outcome.Should().Be(IntakeOutcome.Rejected);

        _store.GetLoad("101", new DateOnly(2026, 11, 24)).Should().Be(CommittedLoad.Empty);
        _store.DecisionEvents().Should().ContainSingle().Which.Should().Match<DecisionEvent>(e => e.EventType == DecisionEvent.OrderRejected && e.Reasons.SequenceEqual(new[] { ReasonCode.PastCutoff }));
    }

    [Fact]
    public void Invalid_message_is_rejected_with_invalid_order_and_explains_why()
    {
        var result = Process("m-015");

        result.Outcome.Should().Be(IntakeOutcome.Invalid);
        result.Reasons.Should().Equal(ReasonCode.InvalidOrder);
        result.Detail.Should().Contain("Unknown store '999'").And.Contain("greater than zero");
        _store.DecisionEvents().Should().ContainSingle().Which.EventType.Should().Be(DecisionEvent.OrderRejected);
    }

    [Fact]
    public void Unknown_message_type_is_invalid()
    {
        var cancelled = TestData.Message("m-001") with { Type = "OrderCancelled" };

        _processor.Process(cancelled).Outcome.Should().Be(IntakeOutcome.Invalid);
    }

    [Fact]
    public void A_failed_transaction_leaves_no_partial_writes()
    {
        var act = () => _store.InTransaction<int>(session =>
        {
            session.SaveLoad("101", Nov23, new CommittedLoad(9, 99));
            throw new InvalidOperationException("crash mid-message");
        });

        act.Should().Throw<InvalidOperationException>();
        _store.GetLoad("101", Nov23).Should().Be(CommittedLoad.Empty);
    }
}
