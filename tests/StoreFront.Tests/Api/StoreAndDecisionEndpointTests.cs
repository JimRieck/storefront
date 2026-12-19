using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using StoreFront.Api.Intake;
using StoreFront.Contracts;

namespace StoreFront.Tests.Api;

public sealed class StoreAndDecisionEndpointTests(IntakeApiFactory factory) : IClassFixture<IntakeApiFactory>
{
    [Fact]
    public async Task Stores_lists_every_configured_store_with_its_carriers()
    {
        var stores = await Get<List<StoreSummaryResponse>>("/stores");

        stores.Select(store => store.StoreId).Should().Equal("101", "245");
        stores[0].TimeZone.Should().Be("America/Detroit");
        stores[0].Carriers.Should().Equal("PARCEL", "LASTMILE");
        stores[1].Carriers.Should().Equal("PARCEL");
    }

    [Fact]
    public async Task Decisions_lists_every_published_decision_in_decided_at_order()
    {
        var decisions = await Get<List<DecisionResponse>>("/decisions");

        decisions.Should().HaveCount(14);
        decisions.Count(decision => decision.Outcome == "Accepted").Should().Be(6);
        decisions.Count(decision => decision.Outcome == "Rejected").Should().Be(8);
        decisions.Select(decision => decision.DecidedAt).Should().BeInAscendingOrder();
        decisions.Should().NotContain(decision => decision.MessageId == "m-004");
    }

    [Fact]
    public async Task Decisions_use_upper_snake_reason_codes_and_keep_details()
    {
        var decisions = await Get<List<DecisionResponse>>("/decisions");

        var m016 = decisions.Single(decision => decision.MessageId == "m-016");
        m016.Reasons.Should().Equal("NO_ORDER_CAPACITY", "NO_ITEM_CAPACITY");
        m016.Details.Should().HaveCount(2);
        m016.ShipDate.Should().Be(new DateOnly(2026, 11, 23));

        var m001 = decisions.Single(decision => decision.MessageId == "m-001");
        m001.Outcome.Should().Be("Accepted");
        m001.Reasons.Should().BeEmpty();
    }

    [Fact]
    public async Task Decisions_can_be_filtered_by_store()
    {
        var decisions = await Get<List<DecisionResponse>>("/decisions?storeId=245");

        decisions.Should().HaveCount(3).And.OnlyContain(decision => decision.StoreId == "245");
    }

    private async Task<T> Get<T>(string path)
    {
        var client = factory.CreateClient();
        await factory.Services.GetRequiredService<IntakeCompletion>().Completed.WaitAsync(TimeSpan.FromSeconds(10));
        return (await client.GetFromJsonAsync<T>(path))!;
    }
}
