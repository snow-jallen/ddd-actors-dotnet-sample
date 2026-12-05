using System.Globalization;

namespace IntA.DriverPrototype.Tests.Usability;

/// <summary>
/// The WCAG 2.2 contrast ratio of two opaque sRGB colours, from 1:1 to 21:1. Normal text needs at
/// least 4.5:1 (success criterion 1.4.3).
/// </summary>
public static class Contrast
{
    public const double MinimumForText = 4.5;

    public static double Ratio(string foreground, string background)
    {
        var (lighter, darker) = (Luminance(foreground), Luminance(background));
        if (lighter < darker)
            (lighter, darker) = (darker, lighter);
        return (lighter + 0.05) / (darker + 0.05);
    }

    // Relative luminance of #RRGGBB, as WCAG 2.2 defines it.
    private static double Luminance(string hex)
    {
        double Channel(int offset)
        {
            var c = int.Parse(hex.AsSpan(1 + offset, 2), NumberStyles.HexNumber) / 255.0;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Channel(0) + 0.7152 * Channel(2) + 0.0722 * Channel(4);
    }
}
