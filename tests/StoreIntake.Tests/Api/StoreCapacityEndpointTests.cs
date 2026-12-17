using System.Net;
using System.Net.Http.Json;
using StoreIntake.Core.Capacity;
using StoreIntake.Host.Api;
using StoreIntake.Host.Serialization;

namespace StoreIntake.Tests.Api;

public class StoreCapacityEndpointTests : IClassFixture<IntakeApiFactory>
{
    private readonly HttpClient _client;

    public StoreCapacityEndpointTests(IntakeApiFactory factory)
    {
        _client = factory.ReplaySampleMessages().CreateClient();
    }

    private Task<StoreCapacityResponse?> GetCapacity(string storeId, string date) => _client.GetFromJsonAsync($"/stores/{storeId}/capacity/{date}", IntakeJsonContext.Default.StoreCapacityResponse);

    [Fact]
    public async Task Base_day_reports_committed_and_remaining_load()
    {
        var response = await GetCapacity("101", "2026-11-23");

        response!.Source.Should().Be(CapacitySource.Base);
        response.Capacity.Should().Be(new LoadCounts(3, 12));
        response.Committed.Should().Be(new LoadCounts(3, 10));
        response.Remaining.Should().Be(new LoadCounts(0, 2));
    }

    [Fact]
    public async Task Carrier_windows_are_in_store_local_time_and_utc()
    {
        var response = await GetCapacity("101", "2026-11-23");

        var parcel = response!.Carriers.Single(c => c.CarrierCode == "PARCEL");
        parcel.CutoffLocal.Should().BeExactly(new DateTimeOffset(2026, 11, 23, 11, 0, 0, TimeSpan.FromHours(-5)));
        parcel.CutoffUtc.Should().Be(new DateTime(2026, 11, 23, 16, 0, 0, DateTimeKind.Utc));
        parcel.StagingDeadlineLocal.Should().BeExactly(new DateTimeOffset(2026, 11, 23, 11, 30, 0, TimeSpan.FromHours(-5)));
        parcel.StagingDeadlineUtc.Should().Be(new DateTime(2026, 11, 23, 16, 30, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task Override_day_reports_the_override_and_its_reason()
    {
        var response = await GetCapacity("101", "2026-11-27");

        response!.Source.Should().Be(CapacitySource.Override);
        response.SourceReason.Should().Be("Black Friday staffing");
        response.Remaining.Should().Be(new LoadCounts(4, 5));
    }

    [Fact]
    public async Task Shut_off_day_reports_zero_capacity_even_with_an_override()
    {
        var response = await GetCapacity("245", "2026-11-24");

        response!.Source.Should().Be(CapacitySource.ShutOff);
        response.SourceReason.Should().Be("Ice storm");
        response.Capacity.Should().Be(new LoadCounts(0, 0));
    }

    [Fact]
    public async Task Source_is_serialized_as_a_name()
    {
        var json = await _client.GetStringAsync("/stores/245/capacity/2026-11-24");

        json.Should().Contain("\"source\":\"ShutOff\"");
    }

    [Fact]
    public async Task Unknown_store_is_not_found()
    {
        var response = await _client.GetAsync("/stores/999/capacity/2026-11-23");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Malformed_date_is_a_bad_request()
    {
        var response = await _client.GetAsync("/stores/101/capacity/next-tuesday");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
