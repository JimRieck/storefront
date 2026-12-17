using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using StoreIntake.Core.Decisions;
using StoreIntake.Core.Intake;
using StoreIntake.Host;
using StoreIntake.Host.Api;
using StoreIntake.Host.Configuration;
using StoreIntake.Host.Messaging;
using StoreIntake.Host.Persistence.Sqlite;
using StoreIntake.Host.Publishing;
using StoreIntake.Host.Serialization;
using StoreIntake.Host.Telemetry;
using StoreIntake.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.ConfigureOpenTelemetryTracerProvider(tracing => tracing.AddSource(IntakeTelemetry.SourceName));
builder.Services.ConfigureOpenTelemetryMeterProvider(metrics => metrics.AddMeter(IntakeTelemetry.SourceName));
builder.Services.ConfigureHttpJsonOptions(json => json.SerializerOptions.TypeInfoResolverChain.Insert(0, IntakeJsonContext.Default));
builder.Services.AddProblemDetails();
builder.Services.Configure<IntakeOptions>(builder.Configuration.GetSection(IntakeOptions.SectionName));
builder.Services.AddSingleton(sp => CapacityConfigLoader.LoadFile(PathResolver.Input(sp.GetRequiredService<IOptions<IntakeOptions>>().Value.CapacityConfigPath)));
builder.Services.AddDbContextFactory<IntakeDbContext>((sp, db) => db.UseSqlite(OutputConnectionString(sp.GetRequiredService<IOptions<IntakeOptions>>().Value.ConnectionString)));
builder.Services.AddSingleton<SqliteIntakeStore>();
builder.Services.AddSingleton<IIntakeStore>(sp => sp.GetRequiredService<SqliteIntakeStore>());
builder.Services.AddSingleton<IIntakeQueries>(sp => sp.GetRequiredService<SqliteIntakeStore>());
builder.Services.AddSingleton<IOutbox>(sp => sp.GetRequiredService<SqliteIntakeStore>());
builder.Services.AddSingleton(DecisionEngine.Default);
builder.Services.AddSingleton<IntakeProcessor>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IDecisionPublisher, DecisionPublisher>();
builder.Services.AddSingleton<OutboxRelay>();
builder.Services.AddHostedService<IntakeConsumerService>();
builder.Services.AddHostedService<OutboxRelayService>();

var app = builder.Build();

app.Services.GetRequiredService<SqliteIntakeStore>().EnsureCreated();

app.MapDefaultEndpoints();
app.MapCapacityEndpoints();

app.Run();

// A relative SQLite file path is created under the working directory, next to the decisions output.
static string OutputConnectionString(string connectionString)
{
    const string prefix = "Data Source=";
    return connectionString.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? prefix + PathResolver.Output(connectionString[prefix.Length..]) : connectionString;
}

// Exposed so integration tests can host the app with WebApplicationFactory.
public partial class Program;
