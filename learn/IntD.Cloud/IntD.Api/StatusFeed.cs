using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace IntD.Api;

/// <summary>
/// The key for a charger vendor's status feed: a secret. In the cloud it is the Key Vault secret
/// StatusFeed--ApiKey; on a laptop, a user secret or the variable StatusFeed__ApiKey.
/// </summary>
public static class StatusFeed
{
    public const string ApiKeyKey = "StatusFeed:ApiKey";

    /// <summary>
    /// The first 12 hex digits of the key's SHA-256: enough to tell which key a pod loaded, and
    /// of no use to anyone who wants to call the feed.
    /// </summary>
    public static string Fingerprint(string apiKey)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(apiKey));
        return "sha256:" + Convert.ToHexStringLower(hash)[..12];
    }
}

/// <summary>
/// Ready only with a key: without one, every charger read fails (section D.5). Not live-tagged,
/// so a missing key takes the pod out of the Service but never restarts it.
/// </summary>
public sealed class StatusFeedKeyCheck(IConfiguration configuration) : IHealthCheck
{
    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(string.IsNullOrWhiteSpace(configuration[StatusFeed.ApiKeyKey])
            ? HealthCheckResult.Unhealthy($"{StatusFeed.ApiKeyKey} is not configured.")
            : HealthCheckResult.Healthy());
}
