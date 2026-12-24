using System.Text;
using System.Text.Encodings.Web;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Options;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Email.Template;

// One look for every email. Mail programs differ in what they keep of a message, so the layout is tables, every colour is written
// on its element in the light palette, and the style block, which some programs drop, only adds the dark one: through the media
// query, and through the attributes Outlook on the web puts on a message it recolours. Outlook on Windows ignores max-width, so
// it gets a table of fixed width in a conditional comment.
internal sealed class EmailTemplate(IOptions<EmailOptions> options, IOptions<WebOriginOptions> web)
{
    private const string Font = "font-family:'Segoe UI',Arial,sans-serif;";

    private const string TableStart = "<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"";

    private static readonly EmailPalette Light = EmailPalette.Light;

    private static readonly string Styles = StyleBlock();

    public string Render(string subject, EmailContent content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentNullException.ThrowIfNull(content);

        var sender = Encode(options.Value.SenderName!);
        var html = new StringBuilder(4096);
        html.Append("<!DOCTYPE html>\n<html lang=\"en-IN\">\n<head>\n<meta charset=\"utf-8\">\n")
            .Append("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">\n")
            .Append("<meta name=\"color-scheme\" content=\"light dark\">\n<meta name=\"supported-color-schemes\" content=\"light dark\">\n")
            .Append("<title>").Append(Encode(subject)).Append("</title>\n<style>\n").Append(Styles).Append("</style>\n</head>\n")
            .Append("<body class=\"page\" style=\"margin:0;padding:0;background-color:").Append(Light.Page).Append(";\">\n")
            .Append(TableStart).Append(" class=\"page\" bgcolor=\"").Append(Light.Page).Append("\" style=\"background-color:").Append(Light.Page).Append(";\">\n")
            .Append("<tr><td align=\"center\" style=\"padding:24px 12px;\">\n")
            .Append("<!--[if mso]><table role=\"presentation\" width=\"600\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"><tr><td><![endif]-->\n")
            .Append(TableStart).Append(" class=\"card\" bgcolor=\"").Append(Light.Card).Append("\" style=\"max-width:600px;background-color:").Append(Light.Card).Append(";border:1px solid ").Append(Light.Line).Append(";\">\n");
        Row(html, 24, $"<p class=\"muted\" style=\"margin:0;{Font}font-size:14px;line-height:20px;color:{Light.Muted};\">{sender}</p>");
        Row(html, 8, $"<h1 class=\"text\" style=\"margin:0;{Font}font-size:22px;line-height:30px;font-weight:600;color:{Light.Text};\">{Encode(content.Heading)}</h1>");
        foreach (var block in content.Blocks)
        {
            Row(html, 16, Block(block));
        }

        html.Append("<tr><td style=\"padding:0 24px 24px;font-size:0;line-height:0;\">&nbsp;</td></tr>\n</table>\n")
            .Append(TableStart).Append(" style=\"max-width:600px;\">\n");
        Row(html, 16, $"<p class=\"muted\" style=\"margin:0;{Font}font-size:13px;line-height:18px;color:{Light.Muted};\">Sent by {sender}. Replies to this email are not read.</p>");
        html.Append("</table>\n<!--[if mso]></td></tr></table><![endif]-->\n</td></tr>\n</table>\n</body>\n</html>\n");

        return html.ToString();
    }

    private static void Row(StringBuilder html, int top, string content) =>
        html.Append("<tr><td style=\"padding:").Append(top).Append("px 24px 0;\">").Append(content).Append("</td></tr>\n");

    private static string Encode(string value) => HtmlEncoder.Default.Encode(value);

    private static string StyleBlock()
    {
        var dark = EmailPalette.Dark;
        (string Name, string Colour, string Background)[] rules =
        [
            ("page", string.Empty, dark.Page),
            ("card", string.Empty, dark.Card),
            ("text", dark.Text, string.Empty),
            ("muted", dark.Muted, string.Empty),
            ("link", dark.Accent, string.Empty),
            ("button", string.Empty, dark.Accent),
            ("button-text", dark.OnAccent, string.Empty),
        ];
        var css = new StringBuilder(":root { color-scheme: light dark; supported-color-schemes: light dark; }\n@media (prefers-color-scheme: dark) {\n");
        foreach (var (name, colour, background) in rules)
        {
            css.Append('.').Append(name).Append(" { ").Append(colour.Length > 0 ? $"color: {colour}" : $"background-color: {background}").Append(" !important; }\n");
        }

        css.Append(".card, .line { border-color: ").Append(dark.Line).Append(" !important; }\n}\n");
        foreach (var (name, colour, background) in rules)
        {
            css.Append(colour.Length > 0 ? "[data-ogsc] ." : "[data-ogsb] .").Append(name).Append(" { ").Append(colour.Length > 0 ? $"color: {colour}" : $"background-color: {background}").Append(" !important; }\n");
        }

        return css.ToString();
    }

    private string Block(EmailBlock block) => block switch
    {
        EmailParagraph paragraph => $"<p class=\"text\" style=\"margin:0;{Font}font-size:16px;line-height:24px;color:{Light.Text};\">{Encode(paragraph.Text)}</p>",
        EmailNote note => $"<p class=\"muted\" style=\"margin:0;{Font}font-size:14px;line-height:20px;color:{Light.Muted};\">{Encode(note.Text)}</p>",
        EmailFacts facts => Facts(facts),
        EmailList list => List(list),
        EmailButton button => Button(button),
        _ => throw new ArgumentException($"The template has no form for {block.GetType().Name}.", nameof(block)),
    };

    private static string Facts(EmailFacts facts)
    {
        var html = new StringBuilder("<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\">\n");
        foreach (var fact in facts.Facts)
        {
            html.Append("<tr><th scope=\"row\" align=\"left\" valign=\"top\" width=\"35%\" class=\"muted line\" style=\"padding:8px 12px 8px 0;border-top:1px solid ").Append(Light.Line).Append(';').Append(Font)
                .Append("font-size:14px;line-height:20px;font-weight:400;color:").Append(Light.Muted).Append(";\">").Append(Encode(fact.Label)).Append("</th>")
                .Append("<td valign=\"top\" class=\"text line\" style=\"padding:8px 0;border-top:1px solid ").Append(Light.Line).Append(';').Append(Font)
                .Append("font-size:16px;line-height:20px;color:").Append(Light.Text).Append(";\">").Append(Encode(fact.Value)).Append("</td></tr>\n");
        }

        return html.Append("</table>").ToString();
    }

    private string List(EmailList list)
    {
        var html = new StringBuilder("<ul class=\"text\" style=\"margin:0;padding:0 0 0 20px;").Append(Font).Append("font-size:16px;line-height:24px;color:").Append(Light.Text).Append(";\">\n");
        foreach (var item in list.Items)
        {
            html.Append("<li style=\"margin:0 0 8px;\">")
                .Append(item.Path is { } path ? $"<a href=\"{Link(path)}\" class=\"link\" style=\"color:{Light.Accent};text-decoration:underline;\">{Encode(item.Text)}</a>" : Encode(item.Text));
            if (item.Detail is { } detail)
            {
                html.Append("<br><span class=\"muted\" style=\"font-size:14px;line-height:20px;color:").Append(Light.Muted).Append(";\">").Append(Encode(detail)).Append("</span>");
            }

            html.Append("</li>\n");
        }

        return html.Append("</ul>").ToString();
    }

    private string Button(EmailButton button) =>
        $"<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"><tr><td class=\"button\" bgcolor=\"{Light.Accent}\" style=\"background-color:{Light.Accent};padding:12px 20px;\">" +
        $"<a href=\"{Link(button.Path)}\" class=\"button-text\" style=\"{Font}font-size:16px;line-height:24px;font-weight:600;color:{Light.OnAccent};text-decoration:none;\">{Encode(button.Label)}</a></td></tr></table>";

    // A path that begins with two slashes, or with a slash and a backslash, names another host to a browser.
    private string Link(string path)
    {
        if (!path.StartsWith('/') || path.StartsWith("//", StringComparison.Ordinal) || path.StartsWith("/\\", StringComparison.Ordinal) || path.Any(char.IsControl))
        {
            throw new ArgumentException($"'{path}' is not the path of a page of the ERP; an email links nowhere else.", nameof(path));
        }

        return Encode($"{web.Value.WebOrigin}{path}");
    }
}
