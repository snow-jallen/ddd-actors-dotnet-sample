using System.Net;
using IntB.ChargerApi;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace IntB.ChargerApi.Tests;

public sealed class HealthEndpointTests : IAsyncDisposable
{
    private readonly WebApplicationFactory<Program> _api = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _api.DisposeAsync();

    [Fact]
    public async Task Given_a_loaded_board_then_the_service_is_alive_and_ready()
    {
        var http = _api.CreateClient();

        (await http.GetStringAsync("/alive", Ct)).ShouldBe("Healthy");
        (await http.GetStringAsync("/health", Ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Given_no_charge_points_then_the_service_is_alive_but_not_ready()
    {
        var http = _api
            .WithWebHostBuilder(web => web.ConfigureTestServices(services =>
                services.AddSingleton(new ChargerBoard([]))))
            .CreateClient();

        var alive = await http.GetAsync("/alive", Ct);
        var health = await http.GetAsync("/health", Ct);

        alive.StatusCode.ShouldBe(HttpStatusCode.OK);
        health.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        (await health.Content.ReadAsStringAsync(Ct)).ShouldBe("Unhealthy");
    }
}
