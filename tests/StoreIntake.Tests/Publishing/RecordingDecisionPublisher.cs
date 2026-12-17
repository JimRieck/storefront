using StoreIntake.Core.Intake;
using StoreIntake.Host.Publishing;

namespace StoreIntake.Tests.Publishing;

public sealed class RecordingDecisionPublisher : IDecisionPublisher
{
    public List<DecisionEvent> Published { get; } = [];

    public Task PublishAsync(IReadOnlyList<DecisionEvent> events, CancellationToken cancellationToken)
    {
        Published.AddRange(events);
        return Task.CompletedTask;
    }
}
