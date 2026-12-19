using StoreFront.Domain.Carriers;

namespace StoreFront.Tests.Carriers;

public sealed class CarrierRulesTests
{
    [Theory]
    [InlineData("101", "PARCEL", "2026-11-23", "2026-11-23T11:00:00-05:00", "2026-11-23T11:30:00-05:00")]
    [InlineData("101", "LASTMILE", "2026-11-23", "2026-11-23T14:00:00-05:00", "2026-11-23T15:30:00-05:00")]
    [InlineData("245", "PARCEL", "2026-11-25", "2026-11-25T11:00:00-06:00", "2026-11-25T11:30:00-06:00")] // Chicago
    [InlineData("101", "PARCEL", "2026-10-30", "2026-10-30T11:00:00-04:00", "2026-10-30T11:30:00-04:00")] // still EDT
    [InlineData("101", "PARCEL", "2026-11-02", "2026-11-02T11:00:00-05:00", "2026-11-02T11:30:00-05:00")] // EST after DST ends
    public void Computes_cutoff_and_staging_in_store_local_time(
        string storeId, string carrierCode, string shipDate, string expectedCutoff, string expectedStaging)
    {
        var deadlines = CarrierRules.ComputeDeadlines(
            TestConfig.Store(storeId), TestConfig.Carrier(carrierCode), DateOnly.Parse(shipDate));

        var cutoff = DateTimeOffset.Parse(expectedCutoff);
        var staging = DateTimeOffset.Parse(expectedStaging);
        Assert.Equal(cutoff, deadlines.CutoffLocal);
        Assert.Equal(cutoff.Offset, deadlines.CutoffLocal.Offset);
        Assert.Equal(staging, deadlines.StagingDeadlineLocal);
        Assert.Equal(staging.Offset, deadlines.StagingDeadlineLocal.Offset);
        Assert.Equal(TimeSpan.Zero, deadlines.CutoffUtc.Offset);
    }

    [Theory]
    [InlineData("101", "PARCEL", "2026-11-23", "2026-11-23T16:00:00Z", "2026-11-23T16:30:00Z")]
    [InlineData("101", "LASTMILE", "2026-11-23", "2026-11-23T19:00:00Z", "2026-11-23T20:30:00Z")]
    [InlineData("245", "PARCEL", "2026-11-25", "2026-11-25T17:00:00Z", "2026-11-25T17:30:00Z")]
    [InlineData("101", "PARCEL", "2026-10-30", "2026-10-30T15:00:00Z", "2026-10-30T15:30:00Z")]
    [InlineData("101", "PARCEL", "2026-11-02", "2026-11-02T16:00:00Z", "2026-11-02T16:30:00Z")]
    public void Utc_deadlines_match(string storeId, string carrierCode, string shipDate, string cutoffUtc, string stagingUtc)
    {
        var deadlines = CarrierRules.ComputeDeadlines(
            TestConfig.Store(storeId), TestConfig.Carrier(carrierCode), DateOnly.Parse(shipDate));

        Assert.Equal(DateTimeOffset.Parse(cutoffUtc), deadlines.CutoffUtc);
        Assert.Equal(DateTimeOffset.Parse(stagingUtc), deadlines.StagingDeadlineUtc);
    }

    [Theory]
    [InlineData("2026-11-23", "2026-11-23T16:00:00Z", false)] // exactly at cutoff is on time
    [InlineData("2026-11-23", "2026-11-23T16:00:01Z", true)]  // one second later is past
    [InlineData("2026-10-30", "2026-10-30T15:30:00Z", true)]  // m-011: EDT cutoff was 15:00Z
    [InlineData("2026-11-02", "2026-11-02T15:30:00Z", false)] // m-012: EST cutoff is 16:00Z
    public void Past_cutoff_only_when_strictly_after(string shipDate, string sentAt, bool expected)
    {
        var deadlines = CarrierRules.ComputeDeadlines(
            TestConfig.Store("101"), TestConfig.Carrier("PARCEL"), DateOnly.Parse(shipDate));

        Assert.Equal(expected, CarrierRules.IsPastCutoff(DateTimeOffset.Parse(sentAt), deadlines));
    }

    [Theory]
    [InlineData("2026-11-26", true)]
    [InlineData("2026-11-25", false)]
    public void Parcel_blackout_dates(string shipDate, bool expected) =>
        Assert.Equal(expected, CarrierRules.IsBlackedOut(TestConfig.Carrier("PARCEL"), DateOnly.Parse(shipDate)));

    [Theory]
    [InlineData("101", "PARCEL", true)]
    [InlineData("101", "LASTMILE", true)]
    [InlineData("245", "PARCEL", true)]
    [InlineData("245", "LASTMILE", false)]
    public void Carrier_assignment(string storeId, string carrierCode, bool expected) =>
        Assert.Equal(expected, CarrierRules.IsAssignedToStore(TestConfig.Store(storeId), carrierCode));
}
