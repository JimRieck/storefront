using StoreFront.Domain.Configuration;

namespace StoreFront.Domain.Orders;

public static class OrderValidator
{
    public static IReadOnlyList<string> Validate(OrderRequest order, CapacityConfig config)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(order.OrderId))
        {
            errors.Add("orderId is required");
        }

        if (!config.TryGetStore(order.StoreId, out _))
        {
            errors.Add($"unknown store '{order.StoreId}'");
        }

        if (order.Lines is null || order.Lines.Count == 0)
        {
            errors.Add("order has no lines");
            return errors;
        }

        for (var i = 0; i < order.Lines.Count; i++)
        {
            var line = order.Lines[i];
            if (string.IsNullOrWhiteSpace(line.Sku))
            {
                errors.Add($"line {i + 1} has no sku");
            }

            if (line.Qty <= 0)
            {
                errors.Add($"line {i + 1} ({line.Sku}) has qty {line.Qty}; qty must be greater than 0");
            }
        }

        return errors;
    }
}
