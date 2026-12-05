using System.Net;
using System.Text.Json;

namespace IntD.Api.Tests;

/// <summary>GET /chargers, asked exactly as Interlude E's driver prototype asks it.</summary>
public sealed class NearbyChargersTests
{
    private static readonly (string, string) Key = (StatusFeed.ApiKeyKey, "local-dev-key");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Given_the_depot_when_the_prototype_asks_then_the_nearest_chargers_first()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var response = await running.Http.GetAsync(
            "/chargers?lat=40.76080&lon=-111.89100&radiusKm=5", Ct);

        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/json");
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe(
            "[{\"id\":\"OHM-SLC-0042\",\"name\":\"Bus depot, public bays\"," +
            "\"latitude\":40.7612,\"longitude\":-111.8905," +
            "\"availableConnectors\":1,\"connectors\":2}," +
            "{\"id\":\"OHM-SLC-0043\",\"name\":\"Bus depot, fleet bay\"," +
            "\"latitude\":40.7609,\"longitude\":-111.8921," +
            "\"availableConnectors\":0,\"connectors\":2}]");
    }

    [Fact]
    public async Task Given_no_charger_within_the_radius_then_an_empty_list()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var body = await running.Http.GetStringAsync(
            "/chargers?lat=37.10000&lon=-113.58000&radiusKm=5", Ct);

        body.ShouldBe("[]");
    }

    [Fact]
    public async Task Given_a_radius_over_the_limit_then_a_validation_problem()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var response = await running.Http.GetAsync(
            "/chargers?lat=40.76080&lon=-111.89100&radiusKm=500", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        problem.RootElement.GetProperty("errors").TryGetProperty("radiusKm", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Given_no_key_when_the_prototype_asks_then_503()
    {
        await using var running = await RunningApp.StartAsync();

        var response = await running.Http.GetAsync(
            "/chargers?lat=40.76080&lon=-111.89100&radiusKm=5", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }
}
