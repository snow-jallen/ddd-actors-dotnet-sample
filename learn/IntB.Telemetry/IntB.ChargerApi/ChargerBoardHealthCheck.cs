using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IntB.ChargerApi;

/// <summary>
/// Ready only when the service has charge points to report on. It stands in for the check a
/// real service needs, "my database answers", which section 18.5 writes for Ohmline's nodes.
/// </summary>
public sealed class ChargerBoardHealthCheck(ChargerBoard board) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(board.ChargePoints > 0
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("No charge points are loaded."));
}
