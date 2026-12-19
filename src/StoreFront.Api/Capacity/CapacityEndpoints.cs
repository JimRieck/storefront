using System.Globalization;

namespace StoreFront.Api.Capacity;

public static class CapacityEndpoints
{
    public static IEndpointRouteBuilder MapCapacityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/stores/{storeId}/capacity/{date}", GetCapacity);
        return endpoints;
    }

    private static IResult GetCapacity(string storeId, string date, CapacitySnapshotBuilder snapshotBuilder)
    {
        if (!DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var shipDate))
        {
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid date", detail: $"'{date}' is not a valid date. Use yyyy-MM-dd, for example 2026-11-23.");
        }

        var snapshot = snapshotBuilder.Build(storeId, shipDate);
        return snapshot is null
            ? Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Store not found", detail: $"Store '{storeId}' is not configured.")
            : Results.Ok(snapshot);
    }
}
