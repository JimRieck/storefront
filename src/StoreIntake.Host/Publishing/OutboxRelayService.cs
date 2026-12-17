using Microsoft.Extensions.Options;

namespace StoreIntake.Host.Publishing;

public sealed class OutboxRelayService(OutboxRelay relay, IOptions<IntakeOptions> options, ILogger<OutboxRelayService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(options.Value.OutboxPollMilliseconds));

        // Publish once at startup so a backlog left by a crash goes out without waiting for the first tick.
        await PublishPendingAsync(stoppingToken);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await PublishPendingAsync(stoppingToken);
        }
    }

    private async Task PublishPendingAsync(CancellationToken stoppingToken)
    {
        var published = await relay.PublishPendingAsync(stoppingToken, options.Value.OutboxBatchSize);
        if (published > 0)
        {
            logger.LogInformation("Published {Count} decision events", published);
        }
    }
}
