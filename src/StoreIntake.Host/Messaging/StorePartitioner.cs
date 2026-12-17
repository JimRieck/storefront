using System.Threading.Channels;
using StoreIntake.Core.Intake;
using StoreIntake.Core.Messages;

namespace StoreIntake.Host.Messaging;

// Every message for a store goes to the same partition, so one worker handles that store in arrival order
// while different stores run in parallel. This is the local stand-in for Service Bus sessions keyed by storeId.
public sealed class StorePartitioner
{
    public const int DefaultCapacityPerPartition = 1024;

    // FNV-1a 32-bit parameters, from the published algorithm.
    private const uint FnvOffsetBasis = 2166136261;
    private const uint FnvPrime = 16777619;

    private readonly Channel<OrderMessage>[] _partitions;

    public StorePartitioner(int partitionCount, int capacityPerPartition = DefaultCapacityPerPartition)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(partitionCount, 1);
        _partitions = [.. Enumerable.Range(0, partitionCount).Select(_ => Channel.CreateBounded<OrderMessage>(new BoundedChannelOptions(capacityPerPartition) { SingleReader = true }))];
    }

    public int PartitionCount => _partitions.Length;

    public int PartitionFor(string storeId) => (int)(StableHash(storeId) % (uint)_partitions.Length);

    public ValueTask EnqueueAsync(OrderMessage message, CancellationToken cancellationToken = default) => _partitions[PartitionFor(message.Payload?.StoreId ?? string.Empty)].Writer.WriteAsync(message, cancellationToken);

    public void Complete()
    {
        foreach (var partition in _partitions)
        {
            partition.Writer.TryComplete();
        }
    }

    public Task RunWorkersAsync(Func<OrderMessage, IntakeResult> process, Action<IntakeResult>? onResult, CancellationToken cancellationToken) => Task.WhenAll(_partitions.Select(partition => Task.Run(() => DrainAsync(partition.Reader, process, onResult, cancellationToken), cancellationToken)));

    private static async Task DrainAsync(ChannelReader<OrderMessage> reader, Func<OrderMessage, IntakeResult> process, Action<IntakeResult>? onResult, CancellationToken cancellationToken)
    {
        await foreach (var message in reader.ReadAllAsync(cancellationToken))
        {
            // Not onResult?.Invoke(process(message)): a null onResult would skip process() too.
            var result = process(message);
            onResult?.Invoke(result);
        }
    }

    // string.GetHashCode is randomized per process; FNV-1a keeps the store-to-partition mapping stable.
    private static uint StableHash(string value)
    {
        var hash = FnvOffsetBasis;
        foreach (var c in value)
        {
            hash = (hash ^ c) * FnvPrime;
        }

        return hash;
    }
}
