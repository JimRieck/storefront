using System.Collections.Concurrent;

namespace StoreFront.Api.Intake;

public sealed class IntakeResultLog
{
    private readonly ConcurrentQueue<IntakeLogEntry> _entries = new();

    public void Add(IntakeLogEntry entry) => _entries.Enqueue(entry);

    public IReadOnlyList<IntakeLogEntry> InArrivalOrder() => _entries.OrderBy(e => e.Sequence).ToList();
}
