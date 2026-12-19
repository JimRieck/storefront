using System.Threading.Channels;
using Microsoft.Extensions.Options;
using StoreFront.Domain.Events;
using StoreFront.Domain.Intake;
using StoreFront.Domain.Messages;
using StoreFront.Infrastructure.Messaging;

namespace StoreFront.Api.Intake;

public sealed class IntakeDispatcher(OrderIntakeProcessor processor, IDecisionPublisher publisher, IntakeResultLog resultLog, IOptions<IntakeOptions> options, ILogger<IntakeDispatcher> logger)
{
    public async Task RunAsync(IAsyncEnumerable<OrderMessage> messages, CancellationToken cancellationToken)
    {
        // Partitioning by store and ship date keeps arrival order within a store/date, so results are deterministic.
        // Correctness does not depend on it: the processor's locks still protect orders that move between partitions.
        var workerCount = Math.Max(1, options.Value.WorkerCount);
        var partitions = Enumerable.Range(0, workerCount)
            .Select(_ => Channel.CreateBounded<SequencedMessage>(new BoundedChannelOptions(100) { SingleReader = true }))
            .ToArray();
        var workers = partitions.Select(partition => Task.Run(() => WorkAsync(partition.Reader, cancellationToken), cancellationToken)).ToArray();

        try
        {
            var sequence = 0;
            await foreach (var message in messages.WithCancellation(cancellationToken))
            {
                var index = MessagePartitioner.IndexFor(MessagePartitioner.KeyFor(message), workerCount);
                await partitions[index].Writer.WriteAsync(new SequencedMessage(sequence++, message), cancellationToken);
            }
        }
        finally
        {
            foreach (var partition in partitions)
            {
                partition.Writer.TryComplete();
            }

            await Task.WhenAll(workers);
        }
    }

    private async Task WorkAsync(ChannelReader<SequencedMessage> reader, CancellationToken cancellationToken)
    {
        await foreach (var (sequence, message) in reader.ReadAllAsync(cancellationToken))
        {
            try
            {
                var result = await processor.ProcessAsync(message, cancellationToken);
                if (DecisionEvents.From(message, result) is { } decision)
                {
                    await publisher.PublishAsync(decision, cancellationToken);
                }

                resultLog.Add(new IntakeLogEntry(sequence, message, result));
                logger.LogInformation("#{Sequence} {MessageId} {OrderId} v{Version}: {Outcome} {Reasons}", sequence, message.MessageId, message.OrderId, message.Version, result.Outcome, result.Decision is { Accepted: false } rejection ? string.Join(",", rejection.Reasons) : string.Empty);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "#{Sequence} {MessageId} failed and was skipped", sequence, message.MessageId);
            }
        }
    }
}
