using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using IntE.DriverConnected.Core.Location;

namespace IntE.DriverConnected.Core.Api;

/// <summary>
/// The driver prototype's typed client (section E.1). The <see cref="HttpClient"/> comes from
/// <c>IHttpClientFactory</c> with its base address and timeout already set, and every call
/// answers with an <see cref="ApiResult{T}"/> instead of throwing (section E.2).
/// </summary>
public sealed class DriverApiClient(HttpClient http)
{
    private static readonly DriverApiJsonContext Json = DriverApiJsonContext.Default;

    /// <summary><c>GET /chargers?lat=&amp;lon=&amp;radiusKm=</c>: charge points nearby.</summary>
    public Task<ApiResult<List<ChargePointSummary>>> GetNearbyAsync(
        GeoPoint near, double radiusKm, CancellationToken cancellationToken)
    {
        var query = string.Create(
            CultureInfo.InvariantCulture,
            $"chargers?lat={near.Latitude:F5}&lon={near.Longitude:F5}&radiusKm={radiusKm}");
        return SendAsync(
            new HttpRequestMessage(HttpMethod.Get, query),
            Json.ListChargePointSummary,
            cancellationToken);
    }

    /// <summary><c>GET /chargers/{id}</c>: one charge point, or 404.</summary>
    public Task<ApiResult<ChargePointSummary>> GetChargePointAsync(
        string id, CancellationToken cancellationToken) =>
        SendAsync(
            new HttpRequestMessage(HttpMethod.Get, $"chargers/{Uri.EscapeDataString(id)}"),
            Json.ChargePointSummary,
            cancellationToken);

    /// <summary><c>POST /journeys</c>. Send the same request again, never a new one.</summary>
    public Task<ApiResult<StartAccepted>> StartChargingAsync(
        StartChargingRequest request, CancellationToken cancellationToken) =>
        SendAsync(
            new HttpRequestMessage(HttpMethod.Post, "journeys")
            {
                Content = JsonContent.Create(request, Json.StartChargingRequest),
            },
            Json.StartAccepted,
            cancellationToken);

    private async Task<ApiResult<T>> SendAsync<T>(
        HttpRequestMessage request, JsonTypeInfo<T> body, CancellationToken cancellationToken)
    {
        using var sending = request;
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            return await ReadAsync(response, body, cancellationToken);
        }
        catch (HttpRequestException failed)
        {
            return new Unreachable($"no connection ({failed.HttpRequestError})");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient.Timeout ran out. The caller did not cancel, so this is an answer.
            return new Unreachable("timeout");
        }
    }

    private static async Task<ApiResult<T>> ReadAsync<T>(
        HttpResponseMessage response, JsonTypeInfo<T> body, CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        return status switch
        {
            >= 200 and < 300 => await ReadBodyAsync(response, body, cancellationToken),
            404 => new NotFound(),
            408 or 429 or >= 500 => new Unreachable($"the server answered {status}"),
            _ => await ReadProblemAsync<T>(response, status, cancellationToken),
        };
    }

    private static async Task<ApiResult<T>> ReadBodyAsync<T>(
        HttpResponseMessage response, JsonTypeInfo<T> body, CancellationToken cancellationToken)
    {
        // A captive portal answers 200 with its sign-in page: an answer, but not Ohmline's.
        if (response.Content.Headers.ContentType?.MediaType is not "application/json")
        {
            return new Unreachable("an answer that is not Ohmline's");
        }

        var value = await response.Content.ReadFromJsonAsync(body, cancellationToken);
        return value is null ? new Unreachable("an empty answer") : new Ok<T>(value);
    }

    private static async Task<ApiResult<T>> ReadProblemAsync<T>(
        HttpResponseMessage response, int status, CancellationToken cancellationToken)
    {
        var problem = await TryReadProblemAsync(response, cancellationToken);
        return problem?.Errors is { Count: > 0 } errors
            ? new Invalid(errors)
            : new Refused(status, problem?.Code ?? "unknown", problem?.Detail);
    }

    private static async Task<Problem?> TryReadProblemAsync(
        HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync(Json.Problem, cancellationToken);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
