using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using StoreIntake.Core.Intake;

namespace StoreIntake.Tests.Api;

// Hosts the real app on a temp database with the background services removed, then replays the sample file
// synchronously, so the API reads a known committed load instead of racing the consumer.
public sealed class IntakeApiFactory : WebApplicationFactory<Program>
{
    private readonly string _outputFolder = Path.Combine(Path.GetTempPath(), $"storeintake-api-{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Intake:ConnectionString", $"Data Source={Path.Combine(_outputFolder, "storeintake.db")};Pooling=False");
        builder.UseSetting("Intake:DecisionsPath", Path.Combine(_outputFolder, "decisions.jsonl"));
        builder.ConfigureTestServices(services => services.RemoveAll<IHostedService>());
    }

    public IntakeApiFactory ReplaySampleMessages()
    {
        var processor = Services.GetRequiredService<IntakeProcessor>();
        foreach (var message in TestData.OrderMessages)
        {
            processor.Process(message);
        }

        return this;
    }
}
