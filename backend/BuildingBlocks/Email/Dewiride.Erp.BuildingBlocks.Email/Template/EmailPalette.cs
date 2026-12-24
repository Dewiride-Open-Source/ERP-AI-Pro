namespace Dewiride.Erp.BuildingBlocks.Email.Template;

// The web app's colours as sRGB, because a mail program reads no oklch. A mail program in dark mode recolours a message that uses
// pure black or white, so neither is used here.
internal sealed record EmailPalette(string Page, string Card, string Text, string Muted, string Line, string Accent, string OnAccent)
{
    public static readonly EmailPalette Light = new("#ECF0F9", "#F8FAFD", "#0F1624", "#5B6375", "#DDE1EA", "#413DD2", "#F8FAFD");

    public static readonly EmailPalette Dark = new("#0A0D16", "#121620", "#EBEEF5", "#989FAB", "#2D3340", "#8798FF", "#090B1E");
}
