using StoreFront.Contracts;
using StoreFront.Domain.Capacity;
using StoreFront.Domain.Carriers;
using StoreFront.Domain.Configuration;
using StoreFront.Domain.Intake;

namespace StoreFront.Api.Capacity;

public sealed class CapacitySnapshotBuilder(CapacityConfig config, ICapacityLedger ledger)
{
    public CapacitySnapshotResponse? Build(string storeId, DateOnly date)
    {
        if (!config.TryGetStore(storeId, out var store))
        {
            return null;
        }

        var capacity = CapacityResolver.Resolve(store, date);
        var committed = ledger.GetLoad(new CapacityKey(store.StoreId, date));
        var remaining = new LoadResponse(Math.Max(0, capacity.MaxOrders - committed.Orders), Math.Max(0, capacity.MaxItems - committed.Items));

        var carriers = new List<CarrierWindowResponse>();
        foreach (var carrierCode in store.Carriers)
        {
            if (!config.TryGetCarrier(carrierCode, out var carrier))
            {
                continue;
            }

            var deadlines = CarrierRules.ComputeDeadlines(store, carrier, date);
            carriers.Add(new CarrierWindowResponse(carrier.CarrierCode, CarrierRules.IsBlackedOut(carrier, date), deadlines.CutoffLocal, deadlines.CutoffUtc, deadlines.StagingDeadlineLocal, deadlines.StagingDeadlineUtc));
        }

        return new CapacitySnapshotResponse(store.StoreId, date, store.TimeZone, new ResolvedCapacityResponse(capacity.MaxOrders, capacity.MaxItems, capacity.Source.ToString(), capacity.Reason), new LoadResponse(committed.Orders, committed.Items), remaining, carriers);
    }
}
