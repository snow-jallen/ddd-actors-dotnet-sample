namespace IntE.DriverConnected.Core.Api;

/// <summary>
/// A problem details body (RFC 9457) as ASP.NET Core writes one: <c>ProblemDetails</c>, or
/// <c>ValidationProblemDetails</c> with <paramref name="Errors"/> per field, plus Ohmline's
/// <paramref name="Code"/> extension. A plain record, because the app references no
/// ASP.NET Core assembly.
/// </summary>
public sealed record Problem(
    string? Type,
    string? Title,
    int? Status,
    string? Detail,
    string? Code,
    Dictionary<string, string[]>? Errors);
