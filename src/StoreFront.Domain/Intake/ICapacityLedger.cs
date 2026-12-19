using StoreFront.Domain.Orders;

namespace StoreFront.Domain.Intake;

public interface ICapacityLedger
{
    CommittedLoad GetLoad(CapacityKey key);

    void Apply(CapacityKey key, int ordersDelta, int itemsDelta);

    IReadOnlyDictionary<CapacityKey, CommittedLoad> GetAll();
}
