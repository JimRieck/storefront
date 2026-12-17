using StoreIntake.Core.Capacity;
using StoreIntake.Core.Configuration;
using StoreIntake.Core.Intake;

namespace StoreIntake.Host.Api;

public static class CapacityEndpoints
{
    public static IEndpointRouteBuilder MapCapacityEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet(ApiRoutes.StoreCapacity, GetStoreCapacity).WithName(nameof(GetStoreCapacity));
        return routes;
    }

    // The date route value binds to DateOnly, so a malformed date is a 400 before this runs.
    private static IResult GetStoreCapacity(string storeId, DateOnly date, CapacityConfig config, IIntakeQueries queries)
    {
        var store = config.FindStore(storeId);
        if (store is null)
        {
            return Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Unknown store", detail: $"Store '{storeId}' is not in the capacity config.");
        }

        var capacity = StoreCapacityCalculator.Calculate(config, store, date, queries.GetLoad(storeId, date));
        return Results.Ok(StoreCapacityResponse.From(capacity));
    }
}
