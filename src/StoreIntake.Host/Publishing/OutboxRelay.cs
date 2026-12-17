namespace StoreIntake.Host.Publishing;

// Publishes committed decisions only. A crash after publishing but before marking means the batch is sent again,
// so delivery is at least once and consumers dedupe on EventId.
public sealed class OutboxRelay(IOutbox outbox, IDecisionPublisher publisher, TimeProvider clock)
{
    public async Task<int> PublishPendingAsync(CancellationToken cancellationToken, int batchSize = 100)
    {
        var batch = outbox.TakeUnpublished(batchSize);
        if (!batch.Any())
        {
            return 0;
        }

        await publisher.PublishAsync(batch, cancellationToken);
        outbox.MarkPublished([.. batch.Select(e => e.EventId)], clock.GetUtcNow());
        return batch.Count;
    }
}
