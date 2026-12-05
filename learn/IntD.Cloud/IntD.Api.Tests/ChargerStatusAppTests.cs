using System.Net;
using Microsoft.Extensions.Configuration;

namespace IntD.Api.Tests;

public sealed class ChargerStatusAppTests
{
    private static readonly (string, string) Key = (StatusFeed.ApiKeyKey, "local-dev-key");

    [Fact]
    public async Task Given_a_key_when_a_charger_is_read_then_its_status_and_the_key_fingerprint()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var body = await running.Http.GetStringAsync(
            "/chargers/OHM-SLC-0042", TestContext.Current.CancellationToken);

        body.ShouldBe(
            "{\"id\":\"OHM-SLC-0042\",\"name\":\"Bus depot, public bays\"," +
            "\"latitude\":40.7612,\"longitude\":-111.8905," +
            "\"availableConnectors\":1,\"connectors\":2,\"status\":\"Available\"," +
            "\"feedKeyFingerprint\":\"sha256:ed5a18fb8f80\"}");
        body.ShouldNotContain("local-dev-key");
    }

    [Fact]
    public async Task Given_an_unknown_charger_when_it_is_read_then_404()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var response = await running.Http.GetAsync(
            "/chargers/OHM-SLC-9999", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Given_no_key_when_a_charger_is_read_then_503()
    {
        await using var running = await RunningApp.StartAsync();

        var response = await running.Http.GetAsync(
            "/chargers/OHM-SLC-0042", TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Given_a_key_when_probed_then_alive_and_ready()
    {
        await using var running = await RunningApp.StartAsync(Key);
        var ct = TestContext.Current.CancellationToken;

        (await running.Http.GetStringAsync(ServiceDefaults.AlivePath, ct)).ShouldBe("Healthy");
        (await running.Http.GetStringAsync(ServiceDefaults.HealthPath, ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Given_no_key_when_probed_then_alive_but_not_ready()
    {
        await using var running = await RunningApp.StartAsync();
        var ct = TestContext.Current.CancellationToken;

        var alive = await running.Http.GetAsync(ServiceDefaults.AlivePath, ct);
        var health = await running.Http.GetAsync(ServiceDefaults.HealthPath, ct);

        alive.StatusCode.ShouldBe(HttpStatusCode.OK);
        health.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await health.Content.ReadAsStringAsync(ct)).ShouldBe("Unhealthy");
    }

    [Fact]
    public async Task Given_no_vault_uri_when_the_host_starts_then_key_vault_is_not_a_source()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var providers = ((IConfigurationRoot)running.App.Configuration).Providers;

        providers.ShouldNotContain(p => p.GetType().Name.Contains("KeyVault"));
    }

    [Fact]
    public async Task Given_both_exporters_when_the_host_starts_then_it_still_answers()
    {
        // Endpoints on the loopback interface that nothing listens on: no telemetry leaves.
        await using var running = await RunningApp.StartAsync(
            Key,
            (ServiceDefaults.OtlpEndpointKey, "http://127.0.0.1:9"),
            (ServiceDefaults.AzureMonitorKey,
                "InstrumentationKey=00000000-0000-0000-0000-000000000000;" +
                "IngestionEndpoint=http://127.0.0.1:9/;LiveEndpoint=http://127.0.0.1:9/"));

        var body = await running.Http.GetStringAsync(
            "/chargers/OHM-SLC-0043", TestContext.Current.CancellationToken);

        body.ShouldContain("\"status\":\"Occupied\"");
    }
}
