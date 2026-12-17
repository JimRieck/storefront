namespace StoreIntake.Core.Messages;

public sealed record OrderMessage(string MessageId, string Type, string OrderId, int Version, DateTimeOffset SentAt, OrderPayload Payload);
