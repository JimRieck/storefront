namespace StoreIntake.Core.Configuration;

public sealed record DateOverride(DateOnly Date, int MaxOrders, int MaxItems, string? Reason);
