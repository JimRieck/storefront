using StoreIntake.Core.Configuration;
using StoreIntake.Core.Messages;

namespace StoreIntake.Core.Intake;

public static class MessageValidator
{
    public static IReadOnlyList<string> Validate(OrderMessage message, CapacityConfig config)
    {
        var problems = new List<string>();

        if (message.Type is not (MessageTypes.OrderCreated or MessageTypes.OrderUpdated))
        {
            problems.Add($"Unknown message type '{message.Type}'");
        }

        if (config.FindStore(message.Payload.StoreId) is null)
        {
            problems.Add($"Unknown store '{message.Payload.StoreId}'");
        }

        if (message.Payload.Items.Count == 0)
        {
            problems.Add("Order has no items");
        }

        if (message.Payload.Items.Any(i => i.Qty <= 0))
        {
            problems.Add("Every item quantity must be greater than zero");
        }

        return problems;
    }
}
