using System.Collections.Concurrent;
using StoreIntake.Core.Capacity;
using StoreIntake.Core.Decisions;
using StoreIntake.Core.Intake;
using StoreIntake.Host.Messaging;

namespace StoreIntake.Tests.Messaging;

public class StorePartitionerTests
{
    [Fact]
    public void A_store_always_maps_to_the_same_partition()
    {
        var first = new StorePartitioner(8);
        var second = new StorePartitioner(8);

        second.PartitionFor("101").Should().Be(first.PartitionFor("101"));
        second.PartitionFor("245").Should().Be(first.PartitionFor("245"));
    }

    [Fact]
    public async Task Each_store_is_handled_in_arrival_order_by_one_partition()
    {
        var partitioner = new StorePartitioner(4);
        var seen = new ConcurrentQueue<(string StoreId, string MessageId)>();

        var workers = partitioner.RunWorkersAsync(message => { seen.Enqueue((message.Payload.StoreId, message.MessageId)); return new IntakeResult(message.MessageId, message.OrderId, message.Version, IntakeOutcome.Accepted, [], null); }, null, CancellationToken.None);
        foreach (var message in TestData.OrderMessages)
        {
            await partitioner.EnqueueAsync(message);
        }

        partitioner.Complete();
        await workers;

        seen.Should().HaveCount(TestData.OrderMessages.Count);
        var store101 = TestData.OrderMessages.Where(m => m.Payload.StoreId == "101").Select(m => m.MessageId);
        seen.Where(s => s.StoreId == "101").Select(s => s.MessageId).Should().Equal(store101);
    }

    [Fact]
    public async Task Replaying_the_file_twice_across_partitions_gives_the_golden_committed_load()
    {
        var store = SqliteTestDatabase.CreateStore();
        var processor = new IntakeProcessor(TestData.CapacityConfig, DecisionEngine.Default, store);
        var partitioner = new StorePartitioner(8);

        var workers = partitioner.RunWorkersAsync(processor.Process, null, CancellationToken.None);
        foreach (var message in TestData.OrderMessages.Concat(TestData.OrderMessages))
        {
            await partitioner.EnqueueAsync(message);
        }

        partitioner.Complete();
        await workers;

        store.GetLoad("101", new DateOnly(2026, 11, 23)).Should().Be(new CommittedLoad(3, 10));
        store.GetLoad("101", new DateOnly(2026, 11, 2)).Should().Be(new CommittedLoad(1, 1));
        store.GetLoad("101", new DateOnly(2026, 11, 27)).Should().Be(new CommittedLoad(1, 15));
        store.GetLoad("245", new DateOnly(2026, 11, 25)).Should().Be(new CommittedLoad(1, 1));
        store.DecisionEvents().Should().HaveCount(14, "the second replay is all duplicates");
    }
}
