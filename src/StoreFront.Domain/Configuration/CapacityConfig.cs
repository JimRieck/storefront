using System.Diagnostics.CodeAnalysis;

namespace StoreFront.Domain.Configuration;

public sealed record CapacityConfig(IReadOnlyList<StoreConfig> Stores, IReadOnlyList<CarrierConfig> Carriers)
{
    public bool TryGetStore(string storeId, [NotNullWhen(true)] out StoreConfig? store)
    {
        store = Stores.FirstOrDefault(s => s.StoreId == storeId);
        return store is not null;
    }

    public bool TryGetCarrier(string carrierCode, [NotNullWhen(true)] out CarrierConfig? carrier)
    {
        carrier = Carriers.FirstOrDefault(c => c.CarrierCode == carrierCode);
        return carrier is not null;
    }
}
