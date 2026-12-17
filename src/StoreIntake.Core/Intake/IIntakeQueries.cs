using StoreIntake.Core.Capacity;

namespace StoreIntake.Core.Intake;

public interface IIntakeQueries
{
    CommittedLoad GetLoad(string storeId, DateOnly shipDate);

    OrderRecord? FindOrder(string orderId);

    IReadOnlyList<DecisionEvent> DecisionEvents();
}
