using System.Globalization;
using System.Xml.Linq;
using static IntA.DriverPrototype.Tests.Usability.HeadXaml;

namespace IntA.DriverPrototype.Tests.Usability;

/// <summary>
/// The part of section A.5's checklist a machine can check. The rest needs a person, a phone,
/// a large font setting and TalkBack.
/// </summary>
public sealed class UsabilityTests
{
    private const double MinimumTouchTarget = 48;
    private static readonly string[] Inputs = ["Button", "Entry", "Picker", "Switch"];

    [Theory]
    [InlineData("Button")]
    [InlineData("Entry")]
    [InlineData("Picker")]
    [InlineData("Switch")]
    public void Every_input_style_makes_a_48_unit_touch_target(string targetType)
    {
        var style = ImplicitStyle(targetType);
        foreach (var property in (string[])["MinimumHeightRequest", "MinimumWidthRequest"])
        {
            var value = SetterValue(style, property);
            value.ShouldNotBeNull($"the {targetType} style sets no {property}");
            double.Parse(value, CultureInfo.InvariantCulture)
                .ShouldBeGreaterThanOrEqualTo(MinimumTouchTarget, $"{targetType}.{property}");
        }
    }

    [Fact]
    public void No_page_shrinks_an_input_or_fixes_a_font_size()
    {
        foreach (var (page, xaml) in Pages())
        foreach (var element in xaml.Descendants())
        {
            var where = $"{page}, <{element.Name.LocalName}>";
            element.Attribute("FontSize").ShouldBeNull($"{where}: font sizes belong in a style");
            ((string?)element.Attribute("FontAutoScalingEnabled"))
                .ShouldNotBe("False", $"{where}: large text must scale");
            if (!Inputs.Contains(element.Name.LocalName))
                continue;
            foreach (var size in (string[])["HeightRequest", "MinimumHeightRequest"])
            {
                if ((string?)element.Attribute(size) is { } value)
                    double.Parse(value, CultureInfo.InvariantCulture)
                        .ShouldBeGreaterThanOrEqualTo(MinimumTouchTarget, where);
            }
        }
    }

    [Fact]
    public void Every_input_has_a_name_a_screen_reader_can_say()
    {
        foreach (var (page, xaml) in Pages())
        foreach (var input in xaml.Descendants().Where(e => Inputs.Contains(e.Name.LocalName)))
        {
            var where = $"{page}, <{input.Name.LocalName}>";
            var description = (string?)input.Attribute("SemanticProperties.Description");
            if (input.Name.LocalName == "Entry")
            {
                // On Android a Description on an Entry breaks TalkBack's editing actions.
                description.ShouldBeNull($"{where}: use a Placeholder, not a Description");
                ((string?)input.Attribute("Placeholder")).ShouldNotBeNullOrWhiteSpace(where);
                continue;
            }
            (description ?? (string?)input.Attribute("Text")).ShouldNotBeNullOrWhiteSpace(where);
        }
    }

    [Theory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public void Every_text_colour_meets_the_contrast_minimum(string theme)
    {
        var colors = Colors();
        var page = ColorKey(SetterValue(ImplicitStyle("Page"), "BackgroundColor")!, theme)!;
        foreach (var style in Styles().Root!.Elements(Maui + "Style"))
        {
            var background = SetterValue(style, "BackgroundColor") is { } b
                ? ColorKey(b, theme)!
                : page;
            foreach (var property in (string[])["TextColor", "PlaceholderColor", "TitleColor"])
            {
                if (SetterValue(style, property) is not { } value)
                    continue;
                var text = ColorKey(value, theme)!;
                Contrast.Ratio(colors[text], colors[background]).ShouldBeGreaterThanOrEqualTo(
                    Contrast.MinimumForText,
                    $"{Describe(style)}.{property}: {text} on {background} ({theme})");
            }
        }
    }

    private static XElement ImplicitStyle(string targetType) =>
        Styles().Root!.Elements(Maui + "Style").Single(s =>
            (string?)s.Attribute("TargetType") == targetType && s.Attribute(X + "Key") is null);

    // Only the style's own setters, not those inside its visual states: WCAG does not ask
    // disabled controls to meet the contrast minimum.
    private static string? SetterValue(XElement style, string property) =>
        style.Elements(Maui + "Setter")
            .Where(s => (string?)s.Attribute("Property") == property)
            .Select(s => (string?)s.Attribute("Value"))
            .SingleOrDefault();

    private static string Describe(XElement style) =>
        (string?)style.Attribute(X + "Key") ?? (string)style.Attribute("TargetType")!;
}
