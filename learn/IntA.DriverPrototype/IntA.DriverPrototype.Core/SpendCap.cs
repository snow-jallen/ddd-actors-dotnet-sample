using System.Globalization;

namespace IntA.DriverPrototype.Core;

/// <summary>
/// The spend cap a driver types on <i>Start charging</i>: the most the session may cost, in USD.
/// Reaching it stops the session. The prototype accepts 5 to 200.
/// </summary>
public static class SpendCap
{
    public const decimal Minimum = 5m;
    public const decimal Maximum = 200m;

    /// <summary>Parses what the driver typed, in their own number format.</summary>
    /// <returns>Null when the amount is valid; otherwise a sentence to show.</returns>
    public static string? Validate(string? text, IFormatProvider format, out decimal amount)
    {
        amount = 0m;
        if (string.IsNullOrWhiteSpace(text))
            return "Enter a spend cap.";
        if (!decimal.TryParse(text, NumberStyles.Number, format, out var parsed))
            return "Enter the spend cap as a number of dollars, such as 40.";
        if (parsed is < Minimum or > Maximum)
            return $"Choose a spend cap from {Minimum:0} to {Maximum:0} dollars.";
        amount = decimal.Round(parsed, 2);
        return null;
    }
}
