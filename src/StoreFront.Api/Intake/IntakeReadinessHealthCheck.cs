using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace StoreFront.Api.Intake;

// /health stays Unhealthy until the startup replay has finished, so callers (and Aspire's WaitFor) don't read a half-filled ledger.
public sealed class IntakeReadinessHealthCheck(IntakeCompletion completion) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var intake = completion.Completed;
        var result = intake.Status switch
        {
            TaskStatus.RanToCompletion => HealthCheckResult.Healthy("intake replay finished"),
            TaskStatus.Faulted => HealthCheckResult.Unhealthy("intake replay failed", intake.Exception?.GetBaseException()),
            _ => HealthCheckResult.Unhealthy("intake replay in progress"),
        };
        return Task.FromResult(result);
    }
}
