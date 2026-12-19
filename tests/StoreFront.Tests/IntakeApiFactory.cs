using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace StoreFront.Tests;

public sealed class IntakeApiFactory : WebApplicationFactory<Program>
{
    private readonly string _outputPath = Path.Combine(Path.GetTempPath(), $"decisions-{Guid.NewGuid():N}.jsonl");

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseSetting("Intake:OutputPath", _outputPath);

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        File.Delete(_outputPath);
    }
}
