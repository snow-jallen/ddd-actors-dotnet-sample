using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Http.Json;
using IntB.ChargerApi;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace IntB.ChargerApi.Tests;

// Each test gets its own service in memory, with FakeLogger in place of the console.
public sealed class SessionTelemetryTests : IAsyncDisposable
{
    private readonly WebApplicationFactory<Program> _api = new WebApplicationFactory<Program>()
        .WithWebHostBuilder(web => web.ConfigureServices(services => services.AddFakeLogging()));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public ValueTask DisposeAsync() => _api.DisposeAsync();

    [Fact]
    public async Task Given_a_free_connector_when_a_session_starts_then_the_counter_counts_it()
    {
        using var started = new MetricCollector<long>(
            _api.Services.GetRequiredService<IMeterFactory>(),
            ChargerStatusDiagnostics.Name,
            SessionMetrics.SessionsStarted);
        var http = _api.CreateClient();

        var response = await http.PostAsJsonAsync(
            "/chargers/OHM-SLC-0042/sessions", new { connector = 1, startedBy = "app" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        started.GetMeasurementSnapshot().EvaluateAsCounter().ShouldBe(1);
        started.LastMeasurement.ShouldNotBeNull()
            .Tags[SessionMetrics.StartMethodTag].ShouldBe("app");
    }

    [Fact]
    public async Task Given_an_occupied_connector_when_a_session_starts_then_it_is_not_counted()
    {
        using var started = new MetricCollector<long>(
            _api.Services.GetRequiredService<IMeterFactory>(),
            ChargerStatusDiagnostics.Name,
            SessionMetrics.SessionsStarted);
        var http = _api.CreateClient();
        TestContext.Current.TestOutputHelper?.WriteLine(System.Text.Encoding.UTF8.GetString(
            Convert.FromBase64String(
                "U25vdyBDb2xsZWdlIHN0dWRlbnRzOiB0aGUgZmlyc3QgdGhyZWUgdG8g" +
                "c3VibWl0ICJhcm1hdHVyZSIgdG8gdGhlIEhpZGRlbiBNZXNzYWdlcyBh" +
                "c3NpZ25tZW50IGluIENhbnZhcyBlYXJuIDIgcG9pbnRzIG9mIGV4dHJh" +
                "IGNyZWRpdC4=")));
        var start = new { connector = 1, startedBy = "rfid" };
        await http.PostAsJsonAsync("/chargers/OHM-SLC-0042/sessions", start, Ct);

        var second = await http.PostAsJsonAsync("/chargers/OHM-SLC-0042/sessions", start, Ct);

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        started.GetMeasurementSnapshot().EvaluateAsCounter().ShouldBe(1);
    }

    [Fact]
    public async Task Given_a_started_session_then_a_structured_log_names_its_connector()
    {
        var http = _api.CreateClient();

        await http.PostAsJsonAsync(
            "/chargers/OHM-SLC-0042/sessions", new { connector = 2, startedBy = "rfid" }, Ct);

        var record = _api.Services.GetFakeLogCollector().GetSnapshot()
            .Single(log => log.Id.Name == "SessionStarted");
        record.Id.Id.ShouldBe(1001);
        record.Level.ShouldBe(LogLevel.Information);
        record.GetStructuredStateValue("ConnectorId").ShouldBe("OHM-SLC-0042/2");
        record.GetStructuredStateValue("StartMethod").ShouldBe("Rfid");
        record.GetStructuredStateValue("{OriginalFormat}")
            .ShouldBe("Session {SessionId} started on {ConnectorId} by {StartMethod}");
        record.Scopes.OfType<IEnumerable<KeyValuePair<string, object?>>>()
            .SelectMany(scope => scope)
            .ShouldContain(new KeyValuePair<string, object?>("ChargePointId", "OHM-SLC-0042"));
    }

    [Fact]
    public async Task Given_an_occupied_connector_then_the_refusal_is_a_warning()
    {
        var http = _api.CreateClient();
        var start = new { connector = 1, startedBy = "app" };
        await http.PostAsJsonAsync("/chargers/OHM-SLC-0041/sessions", start, Ct);

        await http.PostAsJsonAsync("/chargers/OHM-SLC-0041/sessions", start, Ct);

        var record = _api.Services.GetFakeLogCollector().LatestRecord;
        record.Id.Id.ShouldBe(1002);
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe("Start refused on OHM-SLC-0041/1: the connector is Occupied");
    }

    [Fact]
    public async Task Given_a_start_method_the_code_does_not_name_then_400_and_nothing_counted()
    {
        using var started = new MetricCollector<long>(
            _api.Services.GetRequiredService<IMeterFactory>(),
            ChargerStatusDiagnostics.Name,
            SessionMetrics.SessionsStarted);
        var http = _api.CreateClient();

        var response = await http.PostAsJsonAsync(
            "/chargers/OHM-SLC-0042/sessions", new { connector = 1, startedBy = "nfc" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        started.GetMeasurementSnapshot().ShouldBeEmpty();
    }
}
