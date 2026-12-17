namespace StoreIntake.Host.Persistence.Sqlite;

public sealed class CommittedLoadRow
{
    public required string StoreId { get; set; }
    public DateOnly ShipDate { get; set; }
    public int Orders { get; set; }
    public int Items { get; set; }
}
