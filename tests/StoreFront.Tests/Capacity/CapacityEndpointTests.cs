using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using StoreFront.Api;
using StoreFront.Api.Capacity;
using StoreFront.Api.Intake;
using StoreFront.Domain.Capacity;

namespace StoreFront.Tests.Capacity;

public sealed class CapacityEndpointTests(IntakeApiFactory factory) : IClassFixture<IntakeApiFactory>
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    [Fact]
    public async Task Base_day_shows_committed_load_remaining_and_carrier_deadlines()
    {
        var snapshot = await GetSnapshot("101", "2026-11-23");

        snapshot.TimeZone.Should().Be("America/Detroit");
        snapshot.Capacity.Should().Be(new ResolvedCapacityResponse(3, 12, CapacitySource.Base, null));
        snapshot.Committed.Should().Be(new LoadResponse(3, 10));
        snapshot.Remaining.Should().Be(new LoadResponse(0, 2));
        snapshot.Carriers.Select(c => c.CarrierCode).Should().Equal("PARCEL", "LASTMILE");

        var parcel = snapshot.Carriers[0];
        parcel.BlackedOut.Should().BeFalse();
        AssertInstant(parcel.CutoffLocal, "2026-11-23T11:00:00-05:00");
        AssertInstant(parcel.CutoffUtc, "2026-11-23T16:00:00+00:00");
        AssertInstant(parcel.StagingDeadlineLocal, "2026-11-23T11:30:00-05:00");
        AssertInstant(parcel.StagingDeadlineUtc, "2026-11-23T16:30:00+00:00");

        var lastMile = snapshot.Carriers[1];
        AssertInstant(lastMile.CutoffLocal, "2026-11-23T14:00:00-05:00");
        AssertInstant(lastMile.CutoffUtc, "2026-11-23T19:00:00+00:00");
        AssertInstant(lastMile.StagingDeadlineLocal, "2026-11-23T15:30:00-05:00");
        AssertInstant(lastMile.StagingDeadlineUtc, "2026-11-23T20:30:00+00:00");
    }

    [Fact]
    public async Task Override_day_reports_its_source_and_reason()
    {
        var snapshot = await GetSnapshot("101", "2026-11-27");

        snapshot.Capacity.Should().Be(new ResolvedCapacityResponse(5, 20, CapacitySource.Override, "Black Friday staffing"));
        snapshot.Committed.Should().Be(new LoadResponse(1, 15));
        snapshot.Remaining.Should().Be(new LoadResponse(4, 5));
    }

    [Fact]
    public async Task Shut_off_day_has_zero_capacity_and_only_assigned_carriers()
    {
        var snapshot = await GetSnapshot("245", "2026-11-24");

        snapshot.Capacity.Should().Be(new ResolvedCapacityResponse(0, 0, CapacitySource.ShutOff, "Ice storm"));
        snapshot.Remaining.Should().Be(new LoadResponse(0, 0));
        snapshot.Carriers.Select(c => c.CarrierCode).Should().Equal("PARCEL");
    }

    [Fact]
    public async Task Blackout_is_flagged_per_carrier()
    {
        var snapshot = await GetSnapshot("101", "2026-11-26");

        snapshot.Carriers.Should().ContainSingle(c => c.CarrierCode == "PARCEL").Which.BlackedOut.Should().BeTrue();
        snapshot.Carriers.Should().ContainSingle(c => c.CarrierCode == "LASTMILE").Which.BlackedOut.Should().BeFalse();
    }

    [Fact]
    public async Task Cutoff_uses_daylight_time_before_the_dst_change()
    {
        var snapshot = await GetSnapshot("101", "2026-10-30");

        AssertInstant(snapshot.Carriers[0].CutoffLocal, "2026-10-30T11:00:00-04:00");
        AssertInstant(snapshot.Carriers[0].CutoffUtc, "2026-10-30T15:00:00+00:00");
    }

    [Fact]
    public async Task Source_serializes_as_text()
    {
        var response = await Send("/stores/101/capacity/2026-11-27");
        var json = await response.Content.ReadAsStringAsync();

        json.Should().Contain("\"source\":\"Override\"").And.Contain("\"date\":\"2026-11-27\"");
    }

    [Fact]
    public async Task Unknown_store_returns_404()
    {
        var response = await Send("/stores/999/capacity/2026-11-23");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await response.Content.ReadAsStringAsync()).Should().Contain("999");
    }

    [Theory]
    [InlineData("2026-13-45")]
    [InlineData("11-23-2026")]
    public async Task Invalid_date_returns_400(string date)
    {
        var response = await Send($"/stores/101/capacity/{date}");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("yyyy-MM-dd");
    }

    private async Task<HttpResponseMessage> Send(string path)
    {
        var client = factory.CreateClient();
        await factory.Services.GetRequiredService<IntakeCompletion>().Completed.WaitAsync(TimeSpan.FromSeconds(10));
        return await client.GetAsync(path);
    }

    private async Task<CapacitySnapshotResponse> GetSnapshot(string storeId, string date)
    {
        var response = await Send($"/stores/{storeId}/capacity/{date}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<CapacitySnapshotResponse>(JsonOptions))!;
    }

    private static void AssertInstant(DateTimeOffset actual, string expected)
    {
        var expectedValue = DateTimeOffset.Parse(expected);
        actual.Should().Be(expectedValue);
        actual.Offset.Should().Be(expectedValue.Offset);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        ApiJsonOptions.Apply(options);
        return options;
    }
}
