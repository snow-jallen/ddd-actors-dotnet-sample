using System.Globalization;
using IntA.DriverPrototype.Core;

namespace IntA.DriverPrototype.Tests;

public sealed class SpendCapTests
{
    private static readonly CultureInfo UnitedStates = CultureInfo.GetCultureInfo("en-US");
    private static readonly CultureInfo Germany = CultureInfo.GetCultureInfo("de-DE");

    [Theory]
    [InlineData("40", 40.00)]
    [InlineData(" 12.5 ", 12.50)]
    [InlineData("200", 200.00)]
    public void A_cap_in_range_is_accepted(string typed, decimal expected)
    {
        SpendCap.Validate(typed, UnitedStates, out var cap).ShouldBeNull();
        cap.ShouldBe(expected);
    }

    [Theory]
    [InlineData("", "Enter a spend cap.")]
    [InlineData("forty", "Enter the spend cap as a number of dollars, such as 40.")]
    [InlineData("4", "Choose a spend cap from 5 to 200 dollars.")]
    [InlineData("250", "Choose a spend cap from 5 to 200 dollars.")]
    public void A_cap_out_of_range_or_not_a_number_gets_a_sentence(string typed, string message) =>
        SpendCap.Validate(typed, UnitedStates, out _).ShouldBe(message);

    [Fact]
    public void The_drivers_own_number_format_is_respected()
    {
        SpendCap.Validate("12,50", Germany, out var cap).ShouldBeNull();
        cap.ShouldBe(12.50m);
    }
}
