namespace StoreIntake.Host.Persistence.Sqlite;

public sealed class OutboxRow
{
    public long Id { get; set; }
    public required string EventId { get; set; }
    public required string EventType { get; set; }
    public required string OrderId { get; set; }
    public int Version { get; set; }
    public required string StoreId { get; set; }
    public required string Carrier { get; set; }
    public DateOnly ShipDate { get; set; }
    public required string Reasons { get; set; }
    public DateTimeOffset DecidedAt { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
}
