using Microsoft.Extensions.Options;
using StoreIntake.Core.Intake;
using StoreIntake.Core.Messages;
using StoreIntake.Host.Telemetry;

namespace StoreIntake.Host.Messaging;

// Simulates OMS delivery: replays the message file in arrival order through the store partitions.
// Restarting replays it again; every message then comes back as a duplicate, which is the point.
public sealed class IntakeConsumerService(IntakeProcessor processor, IOptions<IntakeOptions> options, ILogger<IntakeConsumerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var messages = OrderMessageReader.ReadFile(PathResolver.Input(options.Value.MessagesPath));
        var partitioner = new StorePartitioner(options.Value.Partitions, options.Value.PartitionCapacity);
        var workers = partitioner.RunWorkersAsync(Process, LogResult, stoppingToken);

        foreach (var message in messages)
        {
            await partitioner.EnqueueAsync(message, stoppingToken);
        }

        partitioner.Complete();
        await workers;
        logger.LogInformation("Replayed {Count} messages from {Path}", messages.Count, options.Value.MessagesPath);
    }

    private IntakeResult Process(OrderMessage message)
    {
        using var activity = IntakeTelemetry.StartProcessing(message);
        var result = processor.Process(message);
        IntakeTelemetry.RecordResult(activity, result);
        return result;
    }

    private void LogResult(IntakeResult result) => logger.LogInformation("{MessageId} {OrderId} v{Version}: {Outcome} {Reasons} {Detail}", result.MessageId, result.OrderId, result.Version, result.Outcome, string.Join(",", result.Reasons), result.Detail);
}
