namespace StoreIntake.Core.Configuration;

public sealed record CapacityLimits(int MaxOrders, int MaxItems)
{
    public static readonly CapacityLimits Zero = new(0, 0);
}
