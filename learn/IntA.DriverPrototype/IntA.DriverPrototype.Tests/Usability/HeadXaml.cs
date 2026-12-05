using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace IntA.DriverPrototype.Tests.Usability;

/// <summary>
/// The head's XAML, read as plain XML from the copies the test project puts in its output
/// folder. No MAUI is loaded, so these checks run anywhere <c>dotnet test</c> runs.
/// </summary>
public static partial class HeadXaml
{
    public static readonly XNamespace Maui = "http://schemas.microsoft.com/dotnet/2021/maui";
    public static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static string Root => Path.Combine(AppContext.BaseDirectory, "Xaml");

    public static IEnumerable<(string Name, XDocument Xaml)> Pages() =>
        Directory.EnumerateFiles(Path.Combine(Root, "Pages"), "*.xaml")
            .Select(path => (Path.GetFileName(path), XDocument.Load(path)));

    public static XDocument Styles() =>
        XDocument.Load(Path.Combine(Root, "Resources", "Styles", "Styles.xaml"));

    /// <summary>Colours by key, from <c>Colors.xaml</c>, as <c>#RRGGBB</c>.</summary>
    public static IReadOnlyDictionary<string, string> Colors() =>
        XDocument.Load(Path.Combine(Root, "Resources", "Styles", "Colors.xaml"))
            .Root!.Elements(Maui + "Color")
            .ToDictionary(c => (string)c.Attribute(X + "Key")!, c => c.Value.Trim());

    /// <summary>
    /// The colour key a setter's value names for one theme: <c>{StaticResource White}</c>, or
    /// one side of <c>{AppThemeBinding Light={StaticResource White}, Dark=...}</c>.
    /// </summary>
    public static string? ColorKey(string value, string theme)
    {
        var themed = Regex.Match(value, theme + @"=\{StaticResource (\w+)\}");
        if (themed.Success)
            return themed.Groups[1].Value;
        var plain = StaticResource().Match(value);
        return plain.Success ? plain.Groups[1].Value : null;
    }

    [GeneratedRegex(@"^\{StaticResource (\w+)\}$")]
    private static partial Regex StaticResource();
}
