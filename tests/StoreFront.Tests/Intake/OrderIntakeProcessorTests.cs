using StoreFront.Domain.Intake;
using StoreFront.Domain.Orders;
using static StoreFront.Tests.Intake.MessageBuilder;

namespace StoreFront.Tests.Intake;

public sealed class OrderIntakeProcessorTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    private readonly IntakeHarness _intake = new();

    [Fact]
    public async Task Duplicate_message_is_processed_once()
    {
        var m001 = Message("m-001", "O-1001", qty: 4);

        var first = await _intake.Process(m001);
        var second = await _intake.Process(m001);

        first.Outcome.Should().Be(IntakeOutcome.Accepted);
        second.Outcome.Should().Be(IntakeOutcome.Duplicate);
        second.Decision.Should().BeNull();
        _intake.Load("101", "2026-11-23").Should().Be(new CommittedLoad(1, 4));
    }

    [Fact]
    public async Task Newer_version_arriving_first_makes_the_older_one_stale()
    {
        var m003 = Message("m-003", "O-1003", version: 2, qty: 5, type: "OrderUpdated", sentAt: "2026-11-22T14:12:00Z");
        var m004 = Message("m-004", "O-1003", version: 1, qty: 2, sentAt: "2026-11-22T14:10:00Z");

        var v2 = await _intake.Process(m003);
        var v1 = await _intake.Process(m004);

        v2.Outcome.Should().Be(IntakeOutcome.Accepted);
        v1.Outcome.Should().Be(IntakeOutcome.Stale);
        _intake.Load("101", "2026-11-23").Should().Be(new CommittedLoad(1, 5));
    }

    [Fact]
    public async Task Update_replaces_the_orders_own_reservation()
    {
        await _intake.Process(Message("a", "O-1", qty: 2));

        var update = await _intake.Process(Message("b", "O-1", version: 2, qty: 6, type: "OrderUpdated"));

        update.Outcome.Should().Be(IntakeOutcome.Accepted);
        _intake.Load("101", "2026-11-23").Should().Be(new CommittedLoad(1, 6));
    }

    [Fact]
    public async Task Update_that_moves_ship_date_moves_the_reservation()
    {
        await _intake.Process(Message("a", "O-1", qty: 3));

        var update = await _intake.Process(Message("b", "O-1", version: 2, qty: 3, shipDate: "2026-11-24", type: "OrderUpdated"));

        update.Outcome.Should().Be(IntakeOutcome.Accepted);
        _intake.Load("101", "2026-11-23").Should().Be(CommittedLoad.Empty);
        _intake.Load("101", "2026-11-24").Should().Be(new CommittedLoad(1, 3));
    }

    [Fact]
    public async Task Update_that_no_longer_fits_is_rejected_and_releases_its_reservation()
    {
        await _intake.Process(Message("a", "O-1", qty: 5));
        await _intake.Process(Message("b", "O-2", qty: 5));

        var update = await _intake.Process(Message("c", "O-1", version: 2, qty: 8, type: "OrderUpdated"));

        update.Outcome.Should().Be(IntakeOutcome.Rejected);
        update.Decision!.Reasons.Should().Equal(ReasonCode.NoItemCapacity);
        _intake.Load("101", "2026-11-23").Should().Be(new CommittedLoad(1, 5));
    }

    [Fact]
    public async Task Rejected_order_is_accepted_when_a_later_version_fits()
    {
        var rejected = await _intake.Process(Message("a", "O-1", qty: 20));
        var accepted = await _intake.Process(Message("b", "O-1", version: 2, qty: 2, type: "OrderUpdated"));

        rejected.Outcome.Should().Be(IntakeOutcome.Rejected);
        accepted.Outcome.Should().Be(IntakeOutcome.Accepted);
        _intake.Load("101", "2026-11-23").Should().Be(new CommittedLoad(1, 2));
    }

    [Fact]
    public async Task Update_for_an_unseen_order_is_treated_as_a_create()
    {
        var result = await _intake.Process(Message("a", "O-NEW", version: 3, qty: 2, type: "OrderUpdated"));

        result.Outcome.Should().Be(IntakeOutcome.Accepted);
        _intake.Load("101", "2026-11-23").Should().Be(new CommittedLoad(1, 2));
    }

    [Fact]
    public async Task Unknown_message_type_is_invalid()
    {
        var result = await _intake.Process(Message("a", "O-1", type: "OrderCancelled"));

        AssertInvalid(result, "unknown message type 'OrderCancelled'");
    }

    [Fact]
    public async Task Null_payload_is_invalid()
    {
        var result = await _intake.Process(Message("a", "O-1") with { Payload = null });

        AssertInvalid(result, "payload is required");
    }

    [Fact]
    public async Task Bad_ship_date_is_invalid()
    {
        var result = await _intake.Process(Message("a", "O-1", shipDate: "2026-13-45"));

        AssertInvalid(result, "shipDate '2026-13-45' is not a valid yyyy-MM-dd date");
    }

    [Fact]
    public async Task Invalid_message_is_deduplicated_and_not_stored()
    {
        var bad = Message("a", "O-1", type: "OrderCancelled");

        await _intake.Process(bad);
        var again = await _intake.Process(bad);

        again.Outcome.Should().Be(IntakeOutcome.Duplicate);
        _intake.Orders.GetAll().Should().BeEmpty();
    }

    [Fact]
    public async Task Concurrent_orders_never_oversell_the_last_slot()
    {
        var messages = Enumerable.Range(1, 40).Select(i => Message($"m-{i}", $"O-{i}", qty: 1));

        var results = await Task.WhenAll(messages.Select(m => Task.Run(() => _intake.Process(m)))).WaitAsync(Timeout);

        results.Count(r => r.Outcome == IntakeOutcome.Accepted).Should().Be(3);
        results.Where(r => r.Outcome == IntakeOutcome.Rejected)
            .Should().HaveCount(37)
            .And.OnlyContain(r => r.Decision!.Reasons.SequenceEqual(new[] { ReasonCode.NoOrderCapacity }));
        _intake.Load("101", "2026-11-23").Should().Be(new CommittedLoad(3, 3));
    }

    [Fact]
    public async Task Same_message_in_parallel_is_accepted_once()
    {
        var message = Message("m-dup", "O-1", qty: 2);

        var results = await Task.WhenAll(Enumerable.Range(0, 25).Select(_ => Task.Run(() => _intake.Process(message)))).WaitAsync(Timeout);

        results.Count(r => r.Outcome == IntakeOutcome.Accepted).Should().Be(1);
        results.Count(r => r.Outcome == IntakeOutcome.Duplicate).Should().Be(24);
        _intake.Load("101", "2026-11-23").Should().Be(new CommittedLoad(1, 2));
    }

    [Fact]
    public async Task Concurrent_moves_between_dates_do_not_deadlock_and_keep_the_ledger_consistent()
    {
        // Each order flips between Monday and Tuesday across versions; messages arrive in random order.
        var messages = Enumerable.Range(1, 10)
            .SelectMany(orderNumber => Enumerable.Range(1, 6).Select(version => Message($"m-{orderNumber}-{version}", $"O-{orderNumber}", version: version, qty: 1 + (version % 3), shipDate: version % 2 == 0 ? "2026-11-24" : "2026-11-23")))
            .OrderBy(_ => Random.Shared.Next())
            .ToList();

        await Parallel.ForEachAsync(messages, new ParallelOptions { MaxDegreeOfParallelism = 8 }, async (m, _) => await _intake.Process(m)).WaitAsync(Timeout);

        var expected = _intake.Orders.GetAll()
            .Where(r => r.Decision.Accepted)
            .GroupBy(r => r.Key)
            .ToDictionary(g => g.Key, g => new CommittedLoad(g.Count(), g.Sum(r => r.Request.TotalItems)));
        var actual = _intake.Ledger.GetAll()
            .Where(kv => kv.Value != CommittedLoad.Empty)
            .ToDictionary(kv => kv.Key, kv => kv.Value);

        actual.Should().BeEquivalentTo(expected);
        _intake.Orders.GetAll().Should().HaveCount(10).And.OnlyContain(r => r.Version == 6);
        foreach (var load in actual.Values)
        {
            load.Orders.Should().BeLessThanOrEqualTo(3);
            load.Items.Should().BeLessThanOrEqualTo(12);
        }
    }

    private static void AssertInvalid(IntakeResult result, string detail)
    {
        result.Outcome.Should().Be(IntakeOutcome.Rejected);
        result.Decision!.Reasons.Should().Equal(ReasonCode.InvalidMessage);
        result.Decision.Details.Should().Contain(detail);
    }
}
