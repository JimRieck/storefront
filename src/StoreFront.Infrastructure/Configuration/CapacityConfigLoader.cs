using System.Text.Json;
using StoreFront.Domain.Carriers;
using StoreFront.Domain.Configuration;

namespace StoreFront.Infrastructure.Configuration;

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
}
