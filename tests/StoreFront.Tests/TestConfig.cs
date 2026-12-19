using StoreFront.Domain.Configuration;
using StoreFront.Infrastructure.Configuration;

namespace StoreFront.Tests;

/// <summary>The real data/capacity-config.json, loaded once for all tests.</summary>
internal static class TestConfig
{
    public static readonly CapacityConfig Sample =
        CapacityConfigLoader.Load(Path.Combine(AppContext.BaseDirectory, "data", "capacity-config.json"));

    public static StoreConfig Store(string storeId) =>
        Sample.TryGetStore(storeId, out var store) ? store : throw new ArgumentException($"No store {storeId}");

    public static CarrierConfig Carrier(string code) =>
        Sample.TryGetCarrier(code, out var carrier) ? carrier : throw new ArgumentException($"No carrier {code}");
}
