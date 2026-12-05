using System.Net;
using System.Text;
using System.Text.Json;

namespace IntD.Api.Tests;

/// <summary>POST /journeys, with the body Interlude E's driver prototype sends.</summary>
public sealed class StartChargingTests
{
    private const string Tap = "019a4f6e-1c00-7d2a-9b3e-5c0a00000042";

    private static readonly (string, string) Key = (StatusFeed.ApiKeyKey, "local-dev-key");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Given_an_available_connector_then_202_with_the_command_id_and_version_1()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var response = await StartAsync(running, Tap, "OHM-SLC-0042/1");

        response.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/json");
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe(
            $"{{\"commandId\":\"{Tap}\",\"version\":1}}");
    }

    [Fact]
    public async Task Given_the_same_command_sent_again_then_its_first_answer_and_one_journey()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var first = await StartAsync(running, Tap, "OHM-SLC-0042/1");
        var resent = await StartAsync(running, Tap, "OHM-SLC-0042/1");
        var another = await StartAsync(running, Guid.CreateVersion7().ToString(), "OHM-SLC-0042/1");

        resent.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        (await resent.Content.ReadAsStringAsync(Ct))
            .ShouldBe(await first.Content.ReadAsStringAsync(Ct));
        (await CodeOf(another)).ShouldBe("connector-busy");
    }

    [Theory]
    [InlineData("OHM-SLC-0042/2", "connector-busy")]
    [InlineData("OHM-SLC-0043/2", "connector-reserved")]
    public async Task Given_a_connector_that_is_not_free_then_409_with_ohmlines_code(
        string connectorId, string code)
    {
        await using var running = await RunningApp.StartAsync(Key);

        var response = await StartAsync(running, Tap, connectorId);

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
        (await CodeOf(response)).ShouldBe(code);
    }

    [Fact]
    public async Task Given_an_unknown_connector_then_404()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var response = await StartAsync(running, Tap, "OHM-SLC-0099/1");

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Given_a_spend_cap_over_500_then_400_with_the_error_for_that_field()
    {
        await using var running = await RunningApp.StartAsync(Key);

        var response = await StartAsync(running, Tap, "OHM-SLC-0042/1", spendCap: 900);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        problem.RootElement.GetProperty("errors").GetProperty("SpendCapAmount")[0].GetString()
            .ShouldBe("The spend cap must be between 1 and 500 USD.");
    }

    [Fact]
    public async Task Given_no_key_when_start_is_sent_then_503()
    {
        await using var running = await RunningApp.StartAsync();

        var response = await StartAsync(running, Tap, "OHM-SLC-0042/1");

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
    }

    private static Task<HttpResponseMessage> StartAsync(
        RunningApp running, string commandId, string connectorId, decimal spendCap = 40) =>
        running.Http.PostAsync("/journeys", new StringContent(
            $"{{\"commandId\":\"{commandId}\",\"connectorId\":\"{connectorId}\"," +
            $"\"spendCapAmount\":{spendCap},\"currency\":\"USD\"}}",
            Encoding.UTF8,
            "application/json"), Ct);

    private static async Task<string?> CodeOf(HttpResponseMessage response)
    {
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        return problem.RootElement.GetProperty("code").GetString();
    }
}
