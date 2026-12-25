namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Template;

// What Outlook makes of a message's colours in dark mode. Outlook on the web turns the lightness of each around over a dark grey and
// keeps its tint (getDarkColor of github.com/microsoft/roosterjs). Outlook for Mac does so with a dark text and shows a light one as
// written; it turns a grey background around over the dark of its own pane and gives every tinted one the same lightness, which was
// read off messages it displayed.
internal static class DarkMode
{
    private const double DarkGrey = 21.247;

    private const double MacPane = 11.26;

    private const double MacTintedBackground = 34.5;

    private const double MacLightText = 50;

    private const double FaintestTint = 1;

    public static (string Text, string Background) OnTheWeb(string text, string background) =>
        (Turned(text, DarkGrey), Turned(background, DarkGrey));

    public static (string Text, string Background) OnTheMac(string text, string background) => (MacText(text), MacBackground(background));

    private static string MacText(string colour) => LabColour.Of(colour).Lightness >= MacLightText ? colour : Turned(colour, DarkGrey);

    private static string MacBackground(string colour)
    {
        var written = LabColour.Of(colour);

        return Math.Sqrt((written.A * written.A) + (written.B * written.B)) < FaintestTint
            ? Turned(colour, MacPane)
            : (written with { Lightness = MacTintedBackground }).ToHex();
    }

    private static string Turned(string colour, double pane)
    {
        var written = LabColour.Of(colour);

        return (written with { Lightness = ((100 - written.Lightness) * (100 - pane) / 100) + pane }).ToHex();
    }
}
