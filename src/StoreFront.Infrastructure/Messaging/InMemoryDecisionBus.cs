using System.Collections.Concurrent;
using System.Threading.Channels;
using StoreFront.Domain.Events;

namespace StoreFront.Infrastructure.Messaging;

public sealed class InMemoryDecisionBus : IDecisionPublisher
{
    private readonly Channel<DecisionEvent> _channel = Channel.CreateUnbounded<DecisionEvent>();
    private readonly ConcurrentQueue<DecisionEvent> _published = new();

    public ChannelReader<DecisionEvent> Reader => _channel.Reader;

    public IReadOnlyList<DecisionEvent> Published => _published.ToArray();

    public async ValueTask PublishAsync(DecisionEvent decision, CancellationToken cancellationToken)
    {
        _published.Enqueue(decision);
        await _channel.Writer.WriteAsync(decision, cancellationToken);
    }

    public void Complete() => _channel.Writer.TryComplete();
}
