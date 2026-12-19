using StoreFront.Domain.Orders;

namespace StoreFront.Domain.Intake;

public sealed record OrderRecord(string OrderId, int Version, OrderRequest Request, OrderDecision Decision, string LastMessageId)
{
    public CapacityKey Key => new(Request.StoreId, Request.ShipDate);
}
