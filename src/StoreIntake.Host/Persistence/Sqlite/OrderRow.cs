namespace StoreIntake.Host.Persistence.Sqlite;

public sealed class OrderRow
{
    public required string OrderId { get; set; }
    public int Version { get; set; }
    public required string StoreId { get; set; }
    public required string Carrier { get; set; }
    public DateOnly ShipDate { get; set; }
    public required string ItemsJson { get; set; }
    public required string Reasons { get; set; }
    public required string LastMessageId { get; set; }
}
