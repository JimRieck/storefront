namespace StoreFront.Domain.Events;

public interface IDecisionPublisher
{
    ValueTask PublishAsync(DecisionEvent decision, CancellationToken cancellationToken);
}
