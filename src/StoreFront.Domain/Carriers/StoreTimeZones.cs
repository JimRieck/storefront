using System.Collections.Concurrent;

namespace StoreFront.Domain.Carriers;

public static class StoreTimeZones
{
    private static readonly ConcurrentDictionary<string, TimeZoneInfo> Cache = new(StringComparer.Ordinal);

    public static TimeZoneInfo Get(string ianaId) => Cache.GetOrAdd(ianaId, TimeZoneInfo.FindSystemTimeZoneById);
}
