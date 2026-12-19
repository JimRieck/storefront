using Microsoft.Extensions.Diagnostics.HealthChecks;
using StoreFront.Api.Intake;

namespace StoreFront.Tests.Intake;

public sealed class IntakeReadinessHealthCheckTests
{
    [Fact]
    public async Task Reports_unhealthy_while_intake_replay_is_in_progress()
    {
        var check = new IntakeReadinessHealthCheck(new IntakeCompletion());

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Be("intake replay in progress");
    }

    [Fact]
    public async Task Reports_healthy_once_intake_replay_has_finished()
    {
        var completion = new IntakeCompletion();
        completion.SetCompleted();

        var result = await new IntakeReadinessHealthCheck(completion).CheckHealthAsync(new HealthCheckContext());

        result.Status.Should().Be(HealthStatus.Healthy);
    }

    [Fact]
    public async Task Reports_unhealthy_when_intake_replay_failed()
    {
        var completion = new IntakeCompletion();
        completion.SetFailed(new InvalidOperationException("bad file"));

        var result = await new IntakeReadinessHealthCheck(completion).CheckHealthAsync(new HealthCheckContext());

        result.Status.Should().Be(HealthStatus.Unhealthy);
        result.Description.Should().Be("intake replay failed");
        result.Exception.Should().BeOfType<InvalidOperationException>();
    }
}
