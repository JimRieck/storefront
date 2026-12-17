namespace StoreIntake.Core.Messages;

public sealed record OrderPayload(string StoreId, string Carrier, DateOnly ShipDate, IReadOnlyList<OrderLine> Items)
{
    public int TotalItems => Items.Sum(i => i.Qty);
}
