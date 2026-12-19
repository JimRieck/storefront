using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoreFront.Api.Intake;
using StoreFront.Domain.Intake;
using StoreFront.Infrastructure.Messaging;
using StoreFront.Infrastructure.Persistence;

namespace StoreFront.Tests.Intake;

internal sealed class ReplayRun
{
    public InMemoryCapacityLedger Ledger { get; } = new();

    public InMemoryDecisionBus Bus { get; } = new();

    public IntakeResultLog Log { get; } = new();

    public static async Task<ReplayRun> ExecuteAsync(int workerCount = 4)
    {
        var run = new ReplayRun();
        var options = Options.Create(new IntakeOptions { WorkerCount = workerCount });
        var processor = new OrderIntakeProcessor(TestConfig.Sample, new InMemoryOrderStore(), run.Ledger, new InMemoryProcessedMessages(), new SemaphoreKeyedLock());
        var dispatcher = new IntakeDispatcher(processor, run.Bus, run.Log, options, NullLogger<IntakeDispatcher>.Instance);
        var source = new JsonFileMessageSource(options);

        await dispatcher.RunAsync(source.ReadAllAsync(CancellationToken.None), CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(10));
        return run;
    }
}
