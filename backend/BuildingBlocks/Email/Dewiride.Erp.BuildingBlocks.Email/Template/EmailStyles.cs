namespace Dewiride.Erp.BuildingBlocks.Email.Template;

// The styles of an email's texts, each written on its element, because some mail programs drop the style block. A line height is a
// length in pixels: classic Outlook ignores a number without a unit and measures a percentage against a taller line than the others.
internal static class EmailStyles
{
    public const string Initial = $"{Base}font-size:16px;line-height:22px;font-weight:700;color:{EmailPalette.OnBrand};";

    public const string Sender = $"{Base}font-size:16px;line-height:22px;font-weight:600;color:{EmailPalette.Text};";

    public const string Area = $"{Base}font-size:12px;line-height:16px;font-weight:600;letter-spacing:0.08em;text-transform:uppercase;color:{EmailPalette.Brand};";

    public const string Heading = $"{Base}font-size:28px;line-height:36px;font-weight:600;letter-spacing:-0.01em;color:{EmailPalette.Text};";

    public const string Paragraph = $"{Base}font-size:16px;line-height:24px;font-weight:400;color:{EmailPalette.Text};";

    public const string Label = $"{Base}font-size:14px;line-height:20px;font-weight:400;color:{EmailPalette.Muted};";

    public const string Value = $"{Base}font-size:14px;line-height:20px;font-weight:600;word-break:break-word;color:{EmailPalette.Text};";

    public const string Item = $"{Base}font-size:15px;line-height:22px;font-weight:600;word-break:break-word;color:{EmailPalette.Text};";

    public const string ItemLink = $"color:{EmailPalette.Brand};text-decoration:none;";

    public const string Button = $"{Base}font-size:15px;line-height:24px;font-weight:600;color:{EmailPalette.OnBrand};text-decoration:none;";

    public const string Note = $"{Base}font-size:13px;line-height:20px;font-weight:400;color:{EmailPalette.Muted};";

    public const string Foot = $"{Base}font-size:12px;line-height:16px;font-weight:400;text-align:center;color:{EmailPalette.Muted};";

    private const string Base = "margin:0;font-family:-apple-system,BlinkMacSystemFont,'Segoe UI',Roboto,'Helvetica Neue',Arial,sans-serif;";
}
