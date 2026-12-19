namespace StoreFront.Domain.Orders;

public sealed record OrderRequest(
    string OrderId,
    string StoreId,
    string CarrierCode,
    DateOnly ShipDate,
    IReadOnlyList<OrderLine> Lines,
    DateTimeOffset SentAt)
{
    public int TotalItems => Lines.Sum(l => l.Qty);
}
