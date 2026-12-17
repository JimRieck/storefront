using StoreIntake.Host.Persistence.Sqlite;

namespace StoreIntake.Tests.Intake;

public sealed class SqliteIntakeProcessorTests() : IntakeProcessorTests<SqliteIntakeStore>(SqliteTestDatabase.CreateStore());
