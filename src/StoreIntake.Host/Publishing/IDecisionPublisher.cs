using StoreIntake.Core.Intake;

namespace StoreIntake.Host.Publishing;

public interface IDecisionPublisher
{
    Task PublishAsync(IReadOnlyList<DecisionEvent> events, CancellationToken cancellationToken);
}
