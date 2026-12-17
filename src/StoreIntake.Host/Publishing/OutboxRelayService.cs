using Microsoft.Extensions.Options;

namespace StoreIntake.Host.Publishing;

public sealed class OutboxRelayService(OutboxRelay relay, IOptions<IntakeOptions> options, ILogger<OutboxRelayService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(options.Value.OutboxPollMilliseconds));
        do
        {
            var published = await relay.PublishPendingAsync(stoppingToken);
            if (published > 0)
            {
                logger.LogInformation("Published {Count} decision events", published);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
