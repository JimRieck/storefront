using System.Text.Json;
using StoreIntake.Core.Messages;
using StoreIntake.Host.Serialization;

namespace StoreIntake.Host.Messaging;

public static class OrderMessageReader
{
    public static IReadOnlyList<OrderMessage> ReadFile(string path) => ParseList(File.ReadAllText(path));

    public static IReadOnlyList<OrderMessage> ParseList(string json) => JsonSerializer.Deserialize(json, IntakeJsonContext.Default.ListOrderMessage) ?? throw new JsonException("Order message list is empty.");
}
