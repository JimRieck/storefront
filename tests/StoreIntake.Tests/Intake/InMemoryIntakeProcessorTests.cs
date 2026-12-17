using StoreIntake.Host.Persistence;

namespace StoreIntake.Tests.Intake;

public sealed class InMemoryIntakeProcessorTests() : IntakeProcessorTests<InMemoryIntakeStore>(new InMemoryIntakeStore());
