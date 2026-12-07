using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Ohmline.Billing.Diagnostics;

/// <summary>
/// <c>/health/ready</c> for Billing: its login works, the migrator has made its tables, and its
/// role may read them. Until then Kubernetes sends it no traffic (section 21.6), as it does for a
/// node that has not joined the cluster. Without this check Billing's readiness ran no checks at
/// all and reported Ready while every request failed on the database.
/// </summary>
internal sealed class BillingReadinessCheck(NpgsqlDataSource database) : IHealthCheck
{
    /// <summary>The tables the API, the feed consumer and the outbox dispatcher use.</summary>
    private const string Probe =
        "SELECT 1 FROM billing.holds, billing.inbox_position, billing.outbox LIMIT 0";

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var command = database.CreateCommand(Probe);
            await command.ExecuteNonQueryAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (NpgsqlException exception)
        {
            // 28P01: the login failed. 42P01: no tables yet. 42501: the role may not read them.
            return new HealthCheckResult(
                context.Registration.FailureStatus,
                "Billing's database is not usable yet.",
                exception);
        }
    }
}
