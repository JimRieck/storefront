using StoreIntake.Core.Capacity;

namespace StoreIntake.Core.Intake;

// One unit of work: everything written through a session commits together or not at all.
public interface IIntakeSession
{
    bool IsProcessed(string messageId);

    void MarkProcessed(IntakeResult result);

    OrderRecord? FindOrder(string orderId);

    void SaveOrder(OrderRecord order);

    CommittedLoad GetLoad(string storeId, DateOnly shipDate);

    void SaveLoad(string storeId, DateOnly shipDate, CommittedLoad load);

    void AddDecisionEvent(DecisionEvent decisionEvent);
}
