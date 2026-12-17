namespace StoreIntake.Host.Persistence.Sqlite;

public sealed class ProcessedMessageRow
{
    public required string MessageId { get; set; }
    public required string OrderId { get; set; }
    public int Version { get; set; }
    public required string Outcome { get; set; }
    public required string Reasons { get; set; }
    public string? Detail { get; set; }
}
