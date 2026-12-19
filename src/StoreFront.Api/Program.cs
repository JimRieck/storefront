using Microsoft.Extensions.Options;
using StoreFront.Api;
using StoreFront.Api.Capacity;
using StoreFront.Api.Decisions;
using StoreFront.Api.Intake;
using StoreFront.Api.Stores;
using StoreFront.Domain.Events;
using StoreFront.Domain.Intake;
using StoreFront.Infrastructure.Configuration;
using StoreFront.Infrastructure.Messaging;
using StoreFront.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.Configure<IntakeOptions>(builder.Configuration.GetSection(IntakeOptions.SectionName));
builder.Services.AddSingleton(sp =>
    CapacityConfigLoader.Load(IntakeOptions.Resolve(sp.GetRequiredService<IOptions<IntakeOptions>>().Value.ConfigPath)));

builder.Services.AddSingleton<IOrderStore, InMemoryOrderStore>();
builder.Services.AddSingleton<ICapacityLedger, InMemoryCapacityLedger>();
builder.Services.AddSingleton<IProcessedMessages, InMemoryProcessedMessages>();
builder.Services.AddSingleton<IKeyedLock, SemaphoreKeyedLock>();
builder.Services.AddSingleton<OrderIntakeProcessor>();

builder.Services.AddSingleton<InMemoryDecisionBus>();
builder.Services.AddSingleton<IDecisionPublisher>(sp => sp.GetRequiredService<InMemoryDecisionBus>());
builder.Services.AddSingleton<IMessageSource, JsonFileMessageSource>();
builder.Services.AddSingleton<IntakeResultLog>();
builder.Services.AddSingleton<IntakeCompletion>();
builder.Services.AddHealthChecks().AddCheck<IntakeReadinessHealthCheck>("intake", tags: ["ready"]);
builder.Services.AddSingleton<IntakeDispatcher>();
builder.Services.AddHostedService<JsonlDecisionWriter>();
builder.Services.AddHostedService<IntakeWorker>();

builder.Services.AddSingleton<CapacitySnapshotBuilder>();
builder.Services.ConfigureHttpJsonOptions(json => ApiJsonOptions.Apply(json.SerializerOptions));
builder.Services.AddProblemDetails();

var app = builder.Build();

app.MapDefaultEndpoints();
app.MapCapacityEndpoints();
app.MapStoreEndpoints();
app.MapDecisionEndpoints();

app.Run();

public partial class Program;
