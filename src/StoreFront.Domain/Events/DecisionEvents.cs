using System.Globalization;
using StoreFront.Domain.Intake;
using StoreFront.Domain.Messages;

namespace StoreFront.Domain.Events;

public static class DecisionEvents
{
    public static DecisionEvent? From(OrderMessage message, IntakeResult result)
    {
        if (result.Outcome is IntakeOutcome.Duplicate or IntakeOutcome.Stale || result.Decision is null)
        {
            return null;
        }

        var payload = message.Payload;
        var messageId = message.MessageId ?? string.Empty;
        var orderId = message.OrderId ?? string.Empty;
        var storeId = payload?.StoreId ?? string.Empty;
        var carrier = payload?.Carrier ?? string.Empty;
        DateOnly? shipDate = DateOnly.TryParseExact(payload?.ShipDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedShipDate)
            ? parsedShipDate
            : null;
        var items = payload?.Items?.Sum(i => i.Qty) ?? 0;

        return result.Decision.Accepted
            ? new OrderAccepted(messageId, orderId, message.Version, storeId, carrier, shipDate, items, message.SentAt)
            : new OrderRejected(messageId, orderId, message.Version, storeId, carrier, shipDate, items, message.SentAt, result.Decision.Reasons, result.Decision.Details);
    }
}
