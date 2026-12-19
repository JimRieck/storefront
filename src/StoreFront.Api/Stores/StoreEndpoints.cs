using StoreFront.Contracts;
using StoreFront.Domain.Configuration;

namespace StoreFront.Api.Stores;

public static class StoreEndpoints
{
    public static IEndpointRouteBuilder MapStoreEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/stores", GetStores);
        return endpoints;
    }

    private static IReadOnlyList<StoreSummaryResponse> GetStores(CapacityConfig config) =>
        config.Stores.Select(store => new StoreSummaryResponse(store.StoreId, store.TimeZone, store.Carriers)).ToList();
}
