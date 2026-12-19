using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using StoreFront.Domain.Carriers;
using StoreFront.Domain.Configuration;

namespace StoreFront.Infrastructure.Configuration;

/// <summary>Loads capacity-config.json into the domain configuration model.</summary>
public static class CapacityConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new HourMinuteTimeOnlyConverter() },
    };

    public static CapacityConfig Load(string path)
    {
        using var stream = File.OpenRead(path);
        var config = JsonSerializer.Deserialize<CapacityConfig>(stream, JsonOptions)
            ?? throw new InvalidDataException($"Capacity config '{path}' is empty.");
        Validate(config);
        return config;
    }

    private static void Validate(CapacityConfig config)
    {
        var carrierCodes = config.Carriers.Select(c => c.CarrierCode).ToHashSet(StringComparer.Ordinal);
        foreach (var store in config.Stores)
        {
            try
            {
                StoreTimeZones.Get(store.TimeZone);
            }
            catch (TimeZoneNotFoundException ex)
            {
                throw new InvalidDataException(
                    $"Store {store.StoreId} has a time zone id that cannot be resolved: '{store.TimeZone}'.", ex);
            }

            var unknown = store.Carriers.Where(c => !carrierCodes.Contains(c)).ToList();
            if (unknown.Count > 0)
            {
                throw new InvalidDataException(
                    $"Store {store.StoreId} lists carriers that are not defined in the carriers list: {string.Join(", ", unknown)}.");
            }
        }
    }

    /// <summary>Reads and writes TimeOnly as "HH:mm", the format pickup windows use.</summary>
    private sealed class HourMinuteTimeOnlyConverter : JsonConverter<TimeOnly>
    {
        private const string Format = "HH:mm";

        public override TimeOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            TimeOnly.ParseExact(reader.GetString()!, Format, CultureInfo.InvariantCulture);

        public override void Write(Utf8JsonWriter writer, TimeOnly value, JsonSerializerOptions options) =>
            writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
    }
}
