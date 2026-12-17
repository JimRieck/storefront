using StoreIntake.Core.Configuration;
using StoreIntake.Core.Messages;
using StoreIntake.Host.Configuration;
using StoreIntake.Host.Messaging;

namespace StoreIntake.Tests;

public static class TestData
{
    private static string PathOf(string file) => Path.Combine(AppContext.BaseDirectory, "data", file);

    public static CapacityConfig CapacityConfig { get; } = CapacityConfigLoader.LoadFile(PathOf("capacity-config.json"));

    public static IReadOnlyList<OrderMessage> OrderMessages { get; } = OrderMessageReader.ReadFile(PathOf("order-messages.json"));

    public static OrderMessage Message(string messageId) => OrderMessages.First(m => m.MessageId == messageId);
}
