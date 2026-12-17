using System.Text.Json;
using Microsoft.Extensions.Options;
using StoreIntake.Core.Intake;
using StoreIntake.Host.Serialization;

namespace StoreIntake.Host.Publishing;

// Appends one JSON line per decision: the output channel a local OMS stub, or a person, can tail.
public sealed class JsonlDecisionPublisher(IOptions<IntakeOptions> options) : IDecisionPublisher
{
    public async Task PublishAsync(IReadOnlyList<DecisionEvent> events, CancellationToken cancellationToken)
    {
        var lines = events.Select(e => JsonSerializer.Serialize(ToMessage(e), IntakeJsonContext.Default.DecisionMessage));
        await File.AppendAllLinesAsync(PathResolver.Output(options.Value.DecisionsPath), lines, cancellationToken);
    }

    public static DecisionMessage ToMessage(DecisionEvent e) => new(e.EventId, e.EventType, e.OrderId, e.Version, e.StoreId, e.Carrier, e.ShipDate, [.. e.Reasons.Select(r => r.ToWireCode())], e.DecidedAt);
}
