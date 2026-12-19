using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace StoreFront.Infrastructure.Messaging;

public sealed class JsonlDecisionWriter(InMemoryDecisionBus bus, IOptions<IntakeOptions> options, ILogger<JsonlDecisionWriter> logger) : BackgroundService
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseUpper) },
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var path = IntakeOptions.Resolve(options.Value.OutputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllTextAsync(path, string.Empty, stoppingToken);
        logger.LogInformation("Writing decision events to {Path}", path);

        await foreach (var decision in bus.Reader.ReadAllAsync(stoppingToken))
        {
            var line = JsonSerializer.Serialize(decision, decision.GetType(), JsonOptions);
            await File.AppendAllTextAsync(path, line + Environment.NewLine, stoppingToken);
        }
    }
}
