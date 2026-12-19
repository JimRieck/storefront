using StoreFront.Domain.Messages;
using StoreFront.Domain.Orders;

namespace StoreFront.Tests.Intake;

internal static class MessageBuilder
{
    public static OrderMessage Message(
        string messageId,
        string orderId,
        int version = 1,
        int qty = 1,
        string shipDate = "2026-11-23",
        string storeId = "101",
        string carrier = "PARCEL",
        string sentAt = "2026-11-22T14:00:00Z",
        string type = "OrderCreated") =>
        new(messageId, type, orderId, version, DateTimeOffset.Parse(sentAt),
            new OrderPayload(storeId, carrier, shipDate, [new OrderLine("SKU-1", qty)]));
}
