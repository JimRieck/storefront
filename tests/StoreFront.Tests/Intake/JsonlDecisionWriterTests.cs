using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using StoreFront.Domain.Events;
using StoreFront.Domain.Orders;
using StoreFront.Infrastructure.Messaging;

namespace StoreFront.Tests.Intake;

public sealed class JsonlDecisionWriterTests
{
    [Fact]
    public async Task Writes_one_json_line_per_event_with_upper_snake_reason_codes()
    {
        var path = Path.Combine(Path.GetTempPath(), $"decisions-{Guid.NewGuid():N}.jsonl");
        var bus = new InMemoryDecisionBus();
        var writer = new JsonlDecisionWriter(bus, Options.Create(new IntakeOptions { OutputPath = path }), NullLogger<JsonlDecisionWriter>.Instance);
        try
        {
            await writer.StartAsync(CancellationToken.None);
            await bus.PublishAsync(new OrderRejected("m-006", "O-1005", 1, "101", "PARCEL", new DateOnly(2026, 11, 23), 1, DateTimeOffset.Parse("2026-11-22T15:00:00Z"), [ReasonCode.NoOrderCapacity], ["orders 3/3 committed"]), CancellationToken.None);
            bus.Complete();
            await writer.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5));

            var lines = await File.ReadAllLinesAsync(path);

            lines.Should().ContainSingle();
            lines[0].Should().Contain("\"eventType\":\"OrderRejected\"")
                .And.Contain("NO_ORDER_CAPACITY")
                .And.Contain("\"shipDate\":\"2026-11-23\"");
        }
        finally
        {
            await writer.StopAsync(CancellationToken.None);
            File.Delete(path);
        }
    }
}
