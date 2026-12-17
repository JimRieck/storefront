using StoreIntake.Core.Intake;

namespace StoreIntake.Host.Publishing;

public interface IOutbox
{
    IReadOnlyList<DecisionEvent> TakeUnpublished(int maxCount);

    void MarkPublished(IReadOnlyList<string> eventIds, DateTimeOffset publishedAt);
}
