using System.Net;
using Npgsql;

namespace Ohmline.Billing.Tests.Diagnostics;

/// <summary>
/// Billing is ready only when its database is usable (section 21.6): Kubernetes must not send it
/// traffic while its login fails or before the migrator has made its tables. It stays live in
/// both cases, so it is not restarted for a problem a restart cannot fix.
/// </summary>
[Trait("Category", "Integration")]
[Collection(PostgresCollection.Name)]
public sealed class ReadinessTests(PostgresFixture postgres)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Given_a_migrated_database_then_billing_is_ready()
    {
        await using var billing = new BillingService(
            await postgres.CreateDatabaseAsync(Ct), new FeedServer());

        var ready = await billing.CreateClient().GetAsync("/health/ready", Ct);

        ready.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Given_a_database_the_migrator_has_not_run_on_then_billing_is_live_but_not_ready()
    {
        await using var billing = new BillingService(
            await postgres.CreateEmptyDatabaseAsync(Ct), new FeedServer());
        var http = billing.CreateClient();

        var ready = await http.GetAsync("/health/ready", Ct);
        var live = await http.GetAsync("/health/live", Ct);

        ready.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        live.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Given_a_login_that_fails_then_billing_is_live_but_not_ready()
    {
        var wrongPassword = new NpgsqlConnectionStringBuilder(
            await postgres.CreateDatabaseAsync(Ct))
        {
            Password = "not-the-password",
        }.ConnectionString;
        await using var billing = new BillingService(wrongPassword, new FeedServer());
        var http = billing.CreateClient();

        var ready = await http.GetAsync("/health/ready", Ct);
        var live = await http.GetAsync("/health/live", Ct);

        ready.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        live.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
