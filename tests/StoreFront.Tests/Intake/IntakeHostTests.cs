using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using StoreFront.Api.Intake;
using StoreFront.Infrastructure.Messaging;

namespace StoreFront.Tests.Intake;

public sealed class IntakeHostTests
{
    [Fact]
    public async Task Host_processes_the_message_file_at_startup()
    {
        var output = Path.Combine(Path.GetTempPath(), $"decisions-{Guid.NewGuid():N}.jsonl");
        var factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(b => b.UseSetting("Intake:OutputPath", output));
        try
        {
            using var client = factory.CreateClient();

            await factory.Services.GetRequiredService<IntakeCompletion>().Completed.WaitAsync(TimeSpan.FromSeconds(10));

            factory.Services.GetRequiredService<InMemoryDecisionBus>().Published.Should().HaveCount(14);
        }
        finally
        {
            await factory.DisposeAsync();
            File.Delete(output);
        }
    }
}
