using System.Collections.Concurrent;

namespace StoreFront.Domain.Carriers;

/// <summary>Caches <see cref="TimeZoneInfo"/> lookups by IANA id (for example America/Detroit).</summary>
public static class StoreTimeZones
{
    private static readonly ConcurrentDictionary<string, TimeZoneInfo> Cache = new(StringComparer.Ordinal);

    /// <exception cref="TimeZoneNotFoundException">The id is not a known time zone.</exception>
    public static TimeZoneInfo Get(string ianaId) => Cache.GetOrAdd(ianaId, TimeZoneInfo.FindSystemTimeZoneById);
}
