using StoreIntake.Core.Decisions;
using StoreIntake.Core.Intake;
using StoreIntake.Host.Publishing;

namespace StoreIntake.Tests.Publishing;

public class OutboxRelayTests
{
    private readonly RecordingDecisionPublisher _publisher = new();
    private readonly OutboxRelay _relay;
    private readonly IntakeProcessor _processor;

    public OutboxRelayTests()
    {
        var store = SqliteTestDatabase.CreateStore();
        _processor = new IntakeProcessor(TestData.CapacityConfig, DecisionEngine.Default, store);
        _relay = new OutboxRelay(store, _publisher, TimeProvider.System);
    }

    [Fact]
    public async Task Committed_decisions_are_published_once()
    {
        _processor.Process(TestData.Message("m-001"));
        _processor.Process(TestData.Message("m-007"));

        (await _relay.PublishPendingAsync(CancellationToken.None)).Should().Be(2);
        (await _relay.PublishPendingAsync(CancellationToken.None)).Should().Be(0);

        _publisher.Published.Select(e => e.OrderId).Should().BeEquivalentTo("O-1001", "O-1006");
    }

    [Fact]
    public async Task Rejections_go_out_with_their_wire_codes()
    {
        _processor.Process(TestData.Message("m-007"));

        await _relay.PublishPendingAsync(CancellationToken.None);

        var message = JsonlDecisionPublisher.ToMessage(_publisher.Published.Single(e => e.OrderId == "O-1006"));
        message.EventType.Should().Be(DecisionEvent.OrderRejected);
        message.ReasonCodes.Should().Equal("PAST_CUTOFF");
    }

    [Fact]
    public async Task Decisions_made_after_a_publish_go_out_in_the_next_batch()
    {
        _processor.Process(TestData.Message("m-001"));
        await _relay.PublishPendingAsync(CancellationToken.None);

        _processor.Process(TestData.Message("m-005"));

        (await _relay.PublishPendingAsync(CancellationToken.None)).Should().Be(1);
        _publisher.Published.Select(e => e.OrderId).Should().Equal("O-1001", "O-1004");
    }
}
