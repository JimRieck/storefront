using StoreIntake.Host.Messaging;
using StoreIntake.Host.Publishing;

namespace StoreIntake.Host;

public sealed class IntakeOptions
{
    public const string SectionName = "Intake";

    public string CapacityConfigPath { get; set; } = "data/capacity-config.json";

    public string MessagesPath { get; set; } = "data/order-messages.json";

    public string DecisionsPath { get; set; } = "out/decisions.jsonl";

    public string ConnectionString { get; set; } = "Data Source=out/storeintake.db";

    public int Partitions { get; set; } = 4;

    public int PartitionCapacity { get; set; } = StorePartitioner.DefaultCapacityPerPartition;

    public int OutboxPollMilliseconds { get; set; } = 500;

    public int OutboxBatchSize { get; set; } = OutboxRelay.DefaultBatchSize;
}
