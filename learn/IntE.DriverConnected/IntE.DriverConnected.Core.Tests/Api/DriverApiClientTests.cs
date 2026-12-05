using System.Net;
using System.Text.Json;
using IntE.DriverConnected.Core.Api;
using IntE.DriverConnected.Core.Location;

namespace IntE.DriverConnected.Core.Tests.Api;

/// <summary>One test per HTTP outcome the app turns into a case of ApiResult (E.2).</summary>
public sealed class DriverApiClientTests
{
    private static readonly GeoPoint Depot = new(40.76080, -111.89100);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Given_chargers_nearby_then_ok_holds_them()
    {
        var server = new FakeServer().Answers(HttpStatusCode.OK, """
            [{"id":"OHM-SLC-0042","name":"Bus depot, public bays","latitude":40.7612,
              "longitude":-111.8905,"availableConnectors":1,"connectors":2}]
            """);

        var result = await new DriverApiClient(server.Client()).GetNearbyAsync(Depot, 5, Ct);

        result.Value.ShouldBeOfType<Ok<List<ChargePointSummary>>>().Value.ShouldBe(
            [new("OHM-SLC-0042", "Bus depot, public bays", 40.7612, -111.8905, 1, 2)]);
        server.Requests.ShouldBe(
            [(HttpMethod.Get, "/chargers?lat=40.76080&lon=-111.89100&radiusKm=5", null)]);
    }

    [Fact]
    public async Task Given_validation_problem_details_then_invalid_holds_the_errors_per_field()
    {
        var server = new FakeServer().Answers(HttpStatusCode.BadRequest, """
            {"type":"https://tools.ietf.org/html/rfc9110#section-15.5.1",
             "title":"One or more validation errors occurred.","status":400,
             "errors":{"SpendCapAmount":["The spend cap must be between 1 and 500 USD."]}}
            """, "application/problem+json");

        var result = await new DriverApiClient(server.Client()).StartChargingAsync(Start(), Ct);

        var invalid = result.Value.ShouldBeOfType<Invalid>();
        invalid.Errors["SpendCapAmount"].ShouldBe(["The spend cap must be between 1 and 500 USD."]);
        ApiText.For(result).ShouldBe("The spend cap must be between 1 and 500 USD.");
    }

    [Fact]
    public async Task Given_a_404_then_not_found()
    {
        var server = new FakeServer().Answers(HttpStatusCode.NotFound);

        var result = await new DriverApiClient(server.Client())
            .GetChargePointAsync("OHM-SLC-0099", Ct);

        result.Value.ShouldBeOfType<NotFound>();
        ApiText.For(result).ShouldBe("Ohmline no longer lists this charge point.");
    }

    [Fact]
    public async Task Given_a_409_problem_then_refused_with_its_code_in_the_drivers_words()
    {
        var server = new FakeServer().Answers(HttpStatusCode.Conflict, """
            {"title":"Connector busy","status":409,"code":"connector-busy"}
            """, "application/problem+json");

        var result = await new DriverApiClient(server.Client()).StartChargingAsync(Start(), Ct);

        result.Value.ShouldBe(new Refused(409, "connector-busy", null));
        ApiText.For(result).ShouldBe("Another car is charging at this connector.");
    }

    [Fact]
    public async Task Given_no_route_to_the_server_then_unreachable()
    {
        var server = new FakeServer().IsUnreachable();

        var result = await new DriverApiClient(server.Client()).GetNearbyAsync(Depot, 5, Ct);

        result.Value.ShouldBe(new Unreachable("no connection (ConnectionError)"));
        ApiText.For(result).ShouldBe(ApiText.CannotReach);
    }

    [Fact]
    public async Task Given_no_answer_within_the_timeout_then_unreachable()
    {
        var server = new FakeServer().NeverAnswers();
        var api = new DriverApiClient(server.Client(timeout: TimeSpan.FromMilliseconds(100)));

        var result = await api.GetNearbyAsync(Depot, 5, Ct);

        result.Value.ShouldBe(new Unreachable("timeout"));
    }

    [Fact]
    public async Task Given_the_caller_cancels_then_the_call_is_cancelled_not_unreachable()
    {
        var server = new FakeServer().NeverAnswers();
        using var leaving = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        leaving.CancelAfter(TimeSpan.FromMilliseconds(100));

        await Should.ThrowAsync<OperationCanceledException>(
            () => new DriverApiClient(server.Client()).GetNearbyAsync(Depot, 5, leaving.Token));
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.GatewayTimeout)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    public async Task Given_a_transient_status_then_unreachable(HttpStatusCode status)
    {
        var server = new FakeServer().Answers(status);

        var result = await new DriverApiClient(server.Client()).StartChargingAsync(Start(), Ct);

        result.Value.ShouldBe(new Unreachable($"the server answered {(int)status}"));
    }

    [Fact]
    public async Task Given_a_captive_portal_page_then_unreachable_not_a_crash()
    {
        var server = new FakeServer().Answers(
            HttpStatusCode.OK, "<html><body>Sign in to Depot Wi-Fi</body></html>", "text/html");

        var result = await new DriverApiClient(server.Client()).GetNearbyAsync(Depot, 5, Ct);

        result.Value.ShouldBe(new Unreachable("an answer that is not Ohmline's"));
    }

    [Fact]
    public async Task Given_a_timeout_when_the_driver_tries_again_then_the_same_command_id_is_sent()
    {
        var server = new FakeServer().Answers(HttpStatusCode.GatewayTimeout)
            .Answers(HttpStatusCode.Accepted, """
                {"commandId":"019a4f6e-1c00-7d2a-9b3e-5c0a00000042","version":1}
                """);
        var api = new DriverApiClient(server.Client());
        var tap = Start();

        (await api.StartChargingAsync(tap, Ct)).Value.ShouldBeOfType<Unreachable>();
        var retry = await api.StartChargingAsync(tap, Ct);

        retry.Value.ShouldBe(new Ok<StartAccepted>(new(tap.CommandId, 1)));
        server.Requests.Select(request => CommandIdIn(request.Body)).ShouldBe(
            [tap.CommandId, tap.CommandId]);
    }

    private static StartChargingRequest Start() => new(
        Guid.Parse("019a4f6e-1c00-7d2a-9b3e-5c0a00000042"), "OHM-SLC-0042/1", 40m, "USD");

    private static Guid CommandIdIn(string? body) =>
        JsonDocument.Parse(body!).RootElement.GetProperty("commandId").GetGuid();
}
