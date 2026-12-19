using StoreFront.Domain.Orders;

namespace StoreFront.Tests.Orders;

internal static class OrderBuilder
{
    public static OrderRequest Order(
        string storeId, string carrier, string shipDate, int qty, string sentAt, string orderId = "O-TEST", string sku = "SKU-1") =>
        new(orderId, storeId, carrier, DateOnly.Parse(shipDate), [new OrderLine(sku, qty)], DateTimeOffset.Parse(sentAt));
}
