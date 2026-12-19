using System.Collections.Concurrent;
using StoreFront.Domain.Intake;

namespace StoreFront.Infrastructure.Persistence;

public sealed class InMemoryProcessedMessages : IProcessedMessages
{
    private readonly ConcurrentDictionary<string, byte> _ids = new(StringComparer.Ordinal);

    public bool Contains(string messageId) => _ids.ContainsKey(messageId);

    public bool Add(string messageId) => _ids.TryAdd(messageId, 0);
}
