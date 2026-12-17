namespace StoreIntake.Core.Configuration;

public sealed record CapacityConfig(IReadOnlyList<StoreConfig> Stores, IReadOnlyList<CarrierConfig> Carriers)
{
    public StoreConfig? FindStore(string storeId) => Stores.FirstOrDefault(s => s.StoreId == storeId);

    public CarrierConfig? FindCarrier(string carrierCode) => Carriers.FirstOrDefault(c => c.CarrierCode == carrierCode);
}
