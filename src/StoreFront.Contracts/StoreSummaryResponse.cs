namespace StoreFront.Contracts;

public sealed record StoreSummaryResponse(string StoreId, string TimeZone, IReadOnlyList<string> Carriers);
