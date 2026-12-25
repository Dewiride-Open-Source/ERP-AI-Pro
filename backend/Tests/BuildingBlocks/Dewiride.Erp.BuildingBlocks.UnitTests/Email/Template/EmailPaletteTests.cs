using Dewiride.Erp.BuildingBlocks.Email.Template;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Template;

// WCAG 2.2 success criterion 1.4.3 asks 4.5:1 of text, whoever chooses the colours it is finally shown in.
public sealed class EmailPaletteTests
{
    private const double MinimumContrast = 4.5;

    private static readonly (string Text, string Background)[] Pairs =
    [
        (EmailPalette.Text, EmailPalette.Page),
        (EmailPalette.Muted, EmailPalette.Page),
        (EmailPalette.Brand, EmailPalette.Page),
        (EmailPalette.OnBrand, EmailPalette.Brand),
    ];

    [Fact]
    public void Colours_AsWritten_AreReadable()
    {
        Assert.All(Pairs, pair => AssertReadable(pair.Text, pair.Background));
    }

    [Fact]
    public void Colours_OutlookOnTheWebInDarkMode_StayReadable()
    {
        Assert.All(Pairs, pair => AssertReadable(DarkMode.OnTheWeb(pair.Text, pair.Background)));
    }

    [Fact]
    public void Colours_OutlookForMacInDarkMode_StayReadable()
    {
        Assert.All(Pairs, pair => AssertReadable(DarkMode.OnTheMac(pair.Text, pair.Background)));
    }

    [Theory]
    [InlineData("#1A1D27", "#FEFEFE", "#E2E6F5", "#1F1F1F")]
    [InlineData("#313543", "#F1F3FE", "#C9CDDF", "#4F515A")]
    [InlineData("#413DD2", "#DDE2F1", "#B297FF", "#4D515E")]
    [InlineData("#FEFEFE", "#413DD2", "#FEFEFE", "#3A39CD")]
    [InlineData("#989FAB", "#121620", "#989FAB", "#4D515D")]
    public void Colours_OutlookForMacInDarkMode_AreTheOnesItWasSeenToShow(string text, string background, string shownText, string shownBackground)
    {
        var (foreground, ground) = DarkMode.OnTheMac(text, background);

        Assert.InRange(LabColour.Of(foreground).DistanceTo(LabColour.Of(shownText)), 0, 1);
        Assert.InRange(LabColour.Of(ground).DistanceTo(LabColour.Of(shownBackground)), 0, 1);
    }

    [Fact]
    public void Page_OutlookForMacInDarkMode_IsAsDarkAsItsOwnPane()
    {
        Assert.InRange(LabColour.Of(DarkMode.OnTheMac(EmailPalette.Text, EmailPalette.Page).Background).Lightness, 0, 15);
    }

    [Fact]
    public void Colours_PureBlackOrWhite_AreNotUsed()
    {
        Assert.All(
            [EmailPalette.Page, EmailPalette.Line, EmailPalette.Text, EmailPalette.Muted, EmailPalette.Brand, EmailPalette.OnBrand],
            colour =>
            {
                Assert.Matches("^#[0-9A-F]{6}$", colour);
                Assert.NotEqual("#000000", colour);
                Assert.NotEqual("#FFFFFF", colour);
            });
    }

    private static void AssertReadable((string Text, string Background) shown) => AssertReadable(shown.Text, shown.Background);

    private static void AssertReadable(string text, string background) =>
        Assert.True(LabColour.Contrast(text, background) >= MinimumContrast, $"{text} on {background} is {LabColour.Contrast(text, background):0.00}:1.");
}
