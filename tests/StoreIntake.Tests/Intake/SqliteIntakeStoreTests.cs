using StoreIntake.Core.Capacity;
using StoreIntake.Core.Decisions;
using StoreIntake.Core.Intake;

namespace StoreIntake.Tests.Intake;

public class SqliteIntakeStoreTests
{
    [Fact]
    public void Orders_load_and_outbox_survive_a_restart()
    {
        var path = SqliteTestDatabase.NewPath();
        new IntakeProcessor(TestData.CapacityConfig, DecisionEngine.Default, SqliteTestDatabase.CreateStore(path)).Process(TestData.Message("m-001"));

        var restarted = SqliteTestDatabase.CreateStore(path);
        var processorAfterRestart = new IntakeProcessor(TestData.CapacityConfig, DecisionEngine.Default, restarted);

        restarted.GetLoad("101", new DateOnly(2026, 11, 23)).Should().Be(new CommittedLoad(1, 4));
        restarted.FindOrder("O-1001")!.Payload.Items.Should().HaveCount(2);
        restarted.DecisionEvents().Should().ContainSingle().Which.EventId.Should().Be("m-001");
        processorAfterRestart.Process(TestData.Message("m-001")).Outcome.Should().Be(IntakeOutcome.Duplicate, "the dedupe record is durable too");
    }
}
