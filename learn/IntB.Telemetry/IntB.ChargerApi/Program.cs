using System.Text.Json;
using System.Text.Json.Serialization;
using IntB.ChargerApi;

var builder = WebApplication.CreateBuilder(args);

// OpenTelemetry for logs, metrics and traces, and the health checks (IntB.ServiceDefaults).
builder.AddServiceDefaults();

builder.Services.ConfigureHttpJsonOptions(options =>
{
    // "rfid" and "app", and nothing else: no numbers, and no missing fields.
    options.SerializerOptions.Converters.Add(
        new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
});

builder.Services.AddSingleton(ChargerBoard.SlcDepot());
builder.Services.AddSingleton<SessionMetrics>();
builder.Services.AddSingleton<SessionStarter>();

// No tag, so /health runs it and /alive does not.
builder.Services.AddHealthChecks().AddCheck<ChargerBoardHealthCheck>("charger-board");

var app = builder.Build();
app.MapDefaultEndpoints();
app.MapChargerEndpoints();
app.Run();

/// <summary>The entry point, visible to WebApplicationFactory in the tests.</summary>
public partial class Program;
