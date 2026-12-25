using System.Globalization;
using System.Text.Encodings.Web;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Options;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Email.Template;

// One look for every email. Mail programs differ in what they keep of a message, so the layout is tables, every style is written on
// its element, and the style block, which some programs drop, only narrows the margins on a phone. Classic Outlook lays a message
// out with Word, which reads neither a maximum width nor the padding of a link and falls back to its own font, so conditional
// comments give it a table of fixed width, a button whose cell is padded and a font it has. A list is rows too, because Word indents
// one and gives it bullets. A border is a cell of the line's colour around one of the page's, because Outlook in dark mode recolours
// a background and leaves a border as light as it was written.
internal sealed class EmailTemplate(IOptions<EmailOptions> options, IOptions<WebOriginOptions> web)
{
    private const string Table = "<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\"";

    private const string StyleSheet = """
        a { text-decoration: none; }
        @media (max-width: 480px) {
        .page { padding: 16px 12px !important; }
        .card { padding: 28px 20px !important; }
        .panel { padding-left: 16px !important; padding-right: 16px !important; }
        }
        """;

    private const string ClassicOutlookFont = "<!--[if mso]><style type=\"text/css\">body, table, td, th, h1, p, a { font-family: 'Segoe UI', Arial, sans-serif !important; }</style><![endif]-->";

    public string Render(string subject, EmailContent content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subject);
        ArgumentNullException.ThrowIfNull(content);

        var sender = options.Value.SenderName!.Trim();
        var blocks = string.Concat(content.Blocks.Select(block => Row(SpaceAbove(block), Block(block))));
        var card = $"{Row(0, Masthead(sender))}{Row(32, Text(EmailStyles.Area, content.Area))}{Row(8, $"<h1 style=\"{EmailStyles.Heading}\">{Encode(content.Heading)}</h1>")}{blocks}";

        return $"""
            <!DOCTYPE html>
            <html lang="en-IN">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{Encode(subject)}</title>
            <style>
            {StyleSheet}
            </style>
            </head>
            <body style="margin:0;padding:0;background-color:{EmailPalette.Page};">
            {ClassicOutlookFont}
            <div style="display:none;">{Encode(Preview(content))}</div>
            {Table} width="100%" bgcolor="{EmailPalette.Page}" style="background-color:{EmailPalette.Page};">
            <tr><td class="page" align="center" style="padding:40px 20px;">
            <!--[if mso]>{Table} width="600"><tr><td><![endif]-->
            {Table} width="100%" style="max-width:600px;">
            {Row(0, Bordered("card", "40px", 16, $"{Table} width=\"100%\">\n{card}</table>"))}{Row(20, Text(EmailStyles.Foot, $"Sent by {sender}. Replies to this email are not read."))}</table>
            <!--[if mso]></td></tr></table><![endif]-->
            </td></tr>
            </table>
            </body>
            </html>

            """;
    }

    private static string Encode(string value) => HtmlEncoder.Default.Encode(value);

    private static string Text(string style, string value) => $"<p style=\"{style}\">{Encode(value)}</p>";

    private static string Row(int spaceAbove, string content) => string.Create(CultureInfo.InvariantCulture, $"<tr><td align=\"left\" style=\"padding:{spaceAbove}px 0 0;\">{content}</td></tr>\n");

    private static int SpaceAbove(EmailBlock block) => block switch
    {
        EmailParagraph => 16,
        EmailFacts or EmailList => 24,
        _ => 28,
    };

    // The inbox shows the start of a message beside its subject, which would otherwise be the sender's name and the heading.
    private static string Preview(EmailContent content) => content.Blocks switch
    {
        [EmailParagraph paragraph, ..] => paragraph.Text,
        [EmailFacts facts, ..] => string.Join(" · ", facts.Facts.Select(fact => fact.Value)),
        [EmailList list, ..] => string.Join(" · ", list.Items.Select(item => item.Text)),
        _ => content.Heading,
    };

    private static string Masthead(string sender) =>
        $"{Table}><tr><td width=\"32\" height=\"32\" align=\"center\" valign=\"middle\" bgcolor=\"{EmailPalette.Brand}\" style=\"width:32px;height:32px;background-color:{EmailPalette.Brand};border-radius:8px;\">" +
        $"<p aria-hidden=\"true\" style=\"{EmailStyles.Initial}\">{Encode(StringInfo.GetNextTextElement(sender).ToUpperInvariant())}</p></td>" +
        $"<td style=\"padding:0 0 0 12px;\">{Text(EmailStyles.Sender, sender)}</td></tr></table>";

    private static string Panel(string content) => Bordered("panel", "14px 24px", 12, content);

    private static string Bordered(string name, string padding, int radius, string content) => string.Create(
        CultureInfo.InvariantCulture,
        $"{Table} width=\"100%\"><tr><td bgcolor=\"{EmailPalette.Line}\" style=\"padding:1px;background-color:{EmailPalette.Line};border-radius:{radius}px;\">" +
        $"{Table} width=\"100%\"><tr><td class=\"{name}\" bgcolor=\"{EmailPalette.Page}\" style=\"padding:{padding};background-color:{EmailPalette.Page};border-radius:{radius - 1}px;\">{content}</td></tr></table></td></tr></table>");

    private string Block(EmailBlock block) => block switch
    {
        EmailParagraph paragraph => Text(EmailStyles.Paragraph, paragraph.Text),
        EmailNote note => Text(EmailStyles.Note, note.Text),
        EmailFacts facts => Panel(Facts(facts)),
        EmailList list => Panel(List(list)),
        EmailButton button => Button(button),
        _ => throw new ArgumentException($"The template has no form for {block.GetType().Name}.", nameof(block)),
    };

    private static string Facts(EmailFacts facts)
    {
        var rows = facts.Facts.Select(fact =>
            $"<tr><th scope=\"row\" width=\"1%\" align=\"left\" valign=\"top\" style=\"padding:10px 24px 10px 0;white-space:nowrap;\">{Text(EmailStyles.Label, fact.Label)}</th>" +
            $"<td align=\"left\" valign=\"top\" style=\"padding:10px 0;\">{Text(EmailStyles.Value, fact.Value)}</td></tr>");

        return $"<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\">{string.Concat(rows)}</table>";
    }

    private string List(EmailList list)
    {
        var rows = list.Items.Select(item =>
        {
            var text = item.Path is { } path ? $"<a href=\"{Link(path)}\" style=\"{EmailStyles.ItemLink}\">{Encode(item.Text)}</a>" : Encode(item.Text);
            var detail = item.Detail is null ? string.Empty : Text(EmailStyles.Label, item.Detail);

            return $"<tr><td align=\"left\" style=\"padding:8px 0;\"><p style=\"{EmailStyles.Item}\">{text}</p>{detail}</td></tr>";
        });

        return $"{Table} width=\"100%\">{string.Concat(rows)}</table>";
    }

    private string Button(EmailButton button) =>
        $"{Table}><tr><!--[if mso]><td bgcolor=\"{EmailPalette.Brand}\" style=\"padding:12px 24px;\"><![endif]-->" +
        $"<!--[if !mso]><!--><td bgcolor=\"{EmailPalette.Brand}\" style=\"background-color:{EmailPalette.Brand};border-radius:8px;\"><!--<![endif]-->" +
        $"<a href=\"{Link(button.Path)}\" style=\"display:inline-block;padding:12px 24px;{EmailStyles.Button}\">{Encode(button.Label)}</a></td></tr></table>";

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
