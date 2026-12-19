using StoreFront.Domain.Orders;

namespace StoreFront.Domain.Messages;

public sealed record OrderPayload(string StoreId, string Carrier, string ShipDate, IReadOnlyList<OrderLine> Items);
