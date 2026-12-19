namespace StoreFront.Api.Capacity;

public sealed record CapacitySnapshotResponse(string StoreId, DateOnly Date, string TimeZone, ResolvedCapacityResponse Capacity, LoadResponse Committed, LoadResponse Remaining, IReadOnlyList<CarrierWindowResponse> Carriers);
