using StoreFront.Domain.Intake;
using StoreFront.Domain.Messages;
using StoreFront.Domain.Orders;
using StoreFront.Infrastructure.Persistence;

namespace StoreFront.Tests.Intake;

internal sealed class IntakeHarness
{
    public InMemoryOrderStore Orders { get; } = new();

    public InMemoryCapacityLedger Ledger { get; } = new();

    public OrderIntakeProcessor Processor { get; }

    public IntakeHarness() =>
        Processor = new OrderIntakeProcessor(TestConfig.Sample, Orders, Ledger, new InMemoryProcessedMessages(), new SemaphoreKeyedLock());

    public Task<IntakeResult> Process(OrderMessage message) => Processor.ProcessAsync(message, CancellationToken.None);

    public CommittedLoad Load(string storeId, string shipDate) =>
        Ledger.GetLoad(new CapacityKey(storeId, DateOnly.Parse(shipDate)));
}
