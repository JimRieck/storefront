using System.Text.Json;
using StoreIntake.Core.Capacity;
using StoreIntake.Core.Decisions;
using StoreIntake.Core.Intake;
using StoreIntake.Core.Messages;
using StoreIntake.Host.Serialization;

namespace StoreIntake.Host.Persistence.Sqlite;

public static class RowMapping
{
    public static string ToColumn(IReadOnlyList<ReasonCode> reasons) => string.Join(',', reasons);

    public static IReadOnlyList<ReasonCode> ToReasons(string column) => [.. column.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Enum.Parse<ReasonCode>)];

    public static OrderRow ToRow(OrderRecord order) => new() { OrderId = order.OrderId, Version = order.Version, StoreId = order.Payload.StoreId, Carrier = order.Payload.Carrier, ShipDate = order.Payload.ShipDate, ItemsJson = JsonSerializer.Serialize([.. order.Payload.Items], IntakeJsonContext.Default.ListOrderLine), Reasons = ToColumn(order.Reasons), LastMessageId = order.LastMessageId };

    public static OrderRecord ToRecord(OrderRow row) => new(row.OrderId, row.Version, new OrderPayload(row.StoreId, row.Carrier, row.ShipDate, JsonSerializer.Deserialize(row.ItemsJson, IntakeJsonContext.Default.ListOrderLine) ?? []), ToReasons(row.Reasons), row.LastMessageId);

    public static CommittedLoad ToLoad(CommittedLoadRow? row) => row is null ? CommittedLoad.Empty : new CommittedLoad(row.Orders, row.Items);

    public static ProcessedMessageRow ToRow(IntakeResult result) => new() { MessageId = result.MessageId, OrderId = result.OrderId, Version = result.Version, Outcome = result.Outcome.ToString(), Reasons = ToColumn(result.Reasons), Detail = result.Detail };

    public static OutboxRow ToRow(DecisionEvent e) => new() { EventId = e.EventId, EventType = e.EventType, OrderId = e.OrderId, Version = e.Version, StoreId = e.StoreId, Carrier = e.Carrier, ShipDate = e.ShipDate, Reasons = ToColumn(e.Reasons), DecidedAt = e.DecidedAt };

    public static DecisionEvent ToEvent(OutboxRow row) => new(row.EventId, row.EventType, row.OrderId, row.Version, row.StoreId, row.Carrier, row.ShipDate, ToReasons(row.Reasons), row.DecidedAt);
}
