using System.Text.Json;
using System.Text.Json.Serialization;

namespace IntE.DriverConnected.Core.Api;

/// <summary>
/// Every body the app reads or writes, serialized by generated code rather than reflection, so
/// that trimming cannot remove what the serializer needs (section 19.2).
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(List<ChargePointSummary>))]
[JsonSerializable(typeof(ChargePointSummary))]
[JsonSerializable(typeof(StartChargingRequest))]
[JsonSerializable(typeof(StartAccepted))]
[JsonSerializable(typeof(Problem))]
internal sealed partial class DriverApiJsonContext : JsonSerializerContext;
