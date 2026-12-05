namespace IntE.DriverConnected.Core.Api;

/// <summary>
/// What one call to Ohmline's server came to, as a value (section 3.5). Every caller must
/// handle every case: the compiler checks the switch (CS8509).
/// </summary>
public union ApiResult<T>(Ok<T>, Invalid, NotFound, Refused, Unreachable);

/// <summary>2xx: the server answered with this.</summary>
public sealed record Ok<T>(T Value);

/// <summary>400 or 422 with errors per field: sending the same request again cannot help.</summary>
public sealed record Invalid(IReadOnlyDictionary<string, string[]> Errors);

/// <summary>404: there is no such charge point, or it is no longer listed.</summary>
public sealed record NotFound;

/// <summary>Another 4xx: the server understood the request and said no, with its code.</summary>
public sealed record Refused(int Status, string Code, string? Detail);

/// <summary>
/// No answer the app can trust: a timeout, no route to the server, a page that is not
/// Ohmline's, or 408, 429 or 5xx. Whether a command was carried out is unknown, so it may only
/// be sent again with the same command id.
/// </summary>
public sealed record Unreachable(string Reason);
