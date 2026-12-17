using System.Net;
using StoreIntake.ServiceDefaults;

namespace StoreIntake.Tests.Api;

public class HealthEndpointTests(IntakeApiFactory factory) : IClassFixture<IntakeApiFactory>
{
    [Theory]
    [InlineData(HealthEndpoints.Ready)]
    [InlineData(HealthEndpoints.Alive)]
    public async Task Health_endpoints_report_healthy(string path)
    {
        var response = await factory.CreateClient().GetAsync(path);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
