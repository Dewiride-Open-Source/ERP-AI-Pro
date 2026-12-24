using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Email.Template;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Template;

// WCAG 2.2 success criterion 1.4.3 asks 4.5:1 of text, and mail programs recolour a message that uses pure black or white.
public sealed class EmailPaletteTests
{
    private const double MinimumContrast = 4.5;

    public static TheoryData<string> Palettes { get; } = new() { "light", "dark" };

    [Theory]
    [MemberData(nameof(Palettes))]
    public void Colours_TextOnEveryBackgroundItIsReadOn_IsReadable(string name)
    {
        var palette = Of(name);

        Assert.All(
            new (string Text, string Background)[]
            {
                (palette.Text, palette.Card),
                (palette.Muted, palette.Card),
                (palette.Muted, palette.Page),
                (palette.Accent, palette.Card),
                (palette.OnAccent, palette.Accent),
            },
            pair => Assert.True(Contrast(pair.Text, pair.Background) >= MinimumContrast, $"{pair.Text} on {pair.Background} is {Contrast(pair.Text, pair.Background):0.00}:1."));
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void Colours_PureBlackOrWhite_AreNotUsed(string name)
    {
        var palette = Of(name);

        Assert.All(
            [palette.Page, palette.Card, palette.Text, palette.Muted, palette.Line, palette.Accent, palette.OnAccent],
            colour =>
            {
                Assert.Matches("^#[0-9A-F]{6}$", colour);
                Assert.NotEqual("#000000", colour);
                Assert.NotEqual("#FFFFFF", colour);
            });
    }

    private static EmailPalette Of(string name) => name == "light" ? EmailPalette.Light : EmailPalette.Dark;

    private static double Contrast(string one, string other)
    {
        var (first, second) = (Luminance(one), Luminance(other));

        return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
    }

    private static double Luminance(string colour) => (0.2126 * Channel(colour, 1)) + (0.7152 * Channel(colour, 3)) + (0.0722 * Channel(colour, 5));

    private static double Channel(string colour, int start)
    {
        var value = int.Parse(colour.AsSpan(start, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;

        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
