using StoreIntake.Core.Capacity;

namespace StoreIntake.Host.Api;

public sealed record StoreCapacityResponse(string StoreId, DateOnly Date, string TimeZone, CapacitySource Source, string? SourceReason, LoadCounts Capacity, LoadCounts Committed, LoadCounts Remaining, IReadOnlyList<CarrierWindowResponse> Carriers)
{
    public static StoreCapacityResponse From(StoreCapacity capacity) => new(capacity.StoreId, capacity.ShipDate, capacity.TimeZone, capacity.Capacity.Source, capacity.Capacity.Reason, new LoadCounts(capacity.Capacity.Limits.MaxOrders, capacity.Capacity.Limits.MaxItems), new LoadCounts(capacity.Committed.Orders, capacity.Committed.Items), new LoadCounts(capacity.Remaining.MaxOrders, capacity.Remaining.MaxItems), [.. capacity.CarrierWindows.Select(w => new CarrierWindowResponse(w.CarrierCode, w.Cutoff, w.Cutoff.UtcDateTime, w.StagingDeadline, w.StagingDeadline.UtcDateTime))]);
}
