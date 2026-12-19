using StoreFront.Infrastructure.Messaging;

namespace StoreFront.Api.Intake;

public sealed class IntakeWorker(IntakeDispatcher dispatcher, IMessageSource source, IntakeResultLog resultLog, IntakeCompletion completion, ILogger<IntakeWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await dispatcher.RunAsync(source.ReadAllAsync(stoppingToken), stoppingToken);

            var summary = resultLog.InArrivalOrder()
                .GroupBy(e => e.Result.Outcome)
                .Select(g => $"{g.Key}={g.Count()}");
            logger.LogInformation("Intake finished: {Summary}", string.Join(", ", summary));
            completion.SetCompleted();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Intake failed");
            completion.SetFailed(ex);
        }
    }
}
