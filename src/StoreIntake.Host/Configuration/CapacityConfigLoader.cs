using System.Text.Json;
using StoreIntake.Core.Configuration;
using StoreIntake.Host.Serialization;

namespace StoreIntake.Host.Configuration;

public static class CapacityConfigLoader
{
    public static CapacityConfig LoadFile(string path) => Parse(File.ReadAllText(path));

    public static CapacityConfig Parse(string json) => JsonSerializer.Deserialize(json, IntakeJsonContext.Default.CapacityConfig) ?? throw new JsonException("Capacity config is empty.");
}
