namespace Dewiride.Erp.BuildingBlocks.Email.Template;

// The web app's colours as sRGB, because a mail program reads no oklch. There is one palette, a light one: a mail program in dark
// mode turns the lightness of a message's colours around itself, so light ones come out dark and dark ones light. It recolours
// pure black and pure white hardest, so neither is used. Text stands on the page or on the brand's colour alone, because Outlook
// for Mac makes the same mid-grey of every tinted background, however light it is written.
internal static class EmailPalette
{
    public const string Page = "#FEFEFE";

    public const string Line = "#C8CDDE";

    public const string Text = "#1A1D27";

    public const string Muted = "#313543";

    public const string Brand = "#413DD2";

    public const string OnBrand = "#FEFEFE";
}
