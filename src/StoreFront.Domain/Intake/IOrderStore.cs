namespace StoreFront.Domain.Intake;

public interface IOrderStore
{
    OrderRecord? Get(string orderId);

    void Save(OrderRecord record);

    IReadOnlyCollection<OrderRecord> GetAll();
}
