namespace IntE.DriverConnected.Core.Api;

/// <summary>What the driver reads for each outcome: a sentence, never a status code.</summary>
public static class ApiText
{
    public const string CannotReach =
        "Ohmline cannot be reached. Check your connection and try again.";

    public static string? For<T>(ApiResult<T> result) => result switch
    {
        Ok<T> => null,
        Invalid invalid => invalid.Errors.Values.SelectMany(messages => messages).FirstOrDefault()
            ?? "Check what you entered and try again.",
        NotFound => "Ohmline no longer lists this charge point.",
        Refused refused => ForCode(refused.Code),
        Unreachable => CannotReach,
        null => throw new InvalidOperationException("The result is default: it holds no case."),
    };

    private static string ForCode(string code) => code switch
    {
        "connector-busy" => "Another car is charging at this connector.",
        "connector-reserved" => "This connector is reserved for another driver.",
        _ => "Ohmline could not do that here. Try another connector.",
    };
}
