using Microsoft.EntityFrameworkCore;

namespace StoreIntake.Host.Persistence.Sqlite;

public sealed class IntakeDbContext(DbContextOptions<IntakeDbContext> options) : DbContext(options)
{
    public DbSet<ProcessedMessageRow> ProcessedMessages => Set<ProcessedMessageRow>();
    public DbSet<OrderRow> Orders => Set<OrderRow>();
    public DbSet<CommittedLoadRow> CommittedLoads => Set<CommittedLoadRow>();
    public DbSet<OutboxRow> Outbox => Set<OutboxRow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProcessedMessageRow>().HasKey(m => m.MessageId);
        modelBuilder.Entity<OrderRow>().HasKey(o => o.OrderId);
        modelBuilder.Entity<CommittedLoadRow>().HasKey(l => new { l.StoreId, l.ShipDate });
        modelBuilder.Entity<OutboxRow>().HasIndex(e => e.EventId).IsUnique();
        modelBuilder.Entity<OutboxRow>().HasIndex(e => e.PublishedAt);
    }
}
