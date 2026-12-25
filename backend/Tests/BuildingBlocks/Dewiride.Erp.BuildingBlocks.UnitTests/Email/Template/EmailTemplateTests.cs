using System.Text.RegularExpressions;
using System.Xml.Linq;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Options;
using Dewiride.Erp.BuildingBlocks.Email.Template;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Template;

public sealed partial class EmailTemplateTests
{
    private const string Markup = "<img src=x onerror=alert(1)> & \"R&D\"";

    private const string EscapedMarkup = "&lt;img src=x onerror=alert(1)&gt; &amp; &quot;R&amp;D&quot;";

    private const string WebOrigin = "https://erp.example.com";

    private static readonly EmailContent EveryBlock = new(
        "The area",
        "The heading",
        [
            new EmailParagraph("The paragraph"),
            new EmailFacts([new EmailFact("The label", "The value")]),
            new EmailList([new EmailListItem("The item", "The detail", "/platform/approvals")]),
            new EmailButton("The button", "/platform/approvals/requests/7"),
            new EmailNote("The note"),
        ]);

    private readonly EmailTemplate _template = TemplateOf("Rao & Sons ERP");

    [Fact]
    public void Render_EveryBlock_WritesEachValueOnce()
    {
        var html = _template.Render("The subject", EveryBlock);

        var shown = html[html.IndexOf("</div>", StringComparison.Ordinal)..];
        Assert.All(
            ["The area", "The heading", "The paragraph", "The label", "The value", "The item", "The detail", "The button", "The note"],
            text => Assert.Equal(2, shown.Split(text).Length));
        Assert.Contains("<title>The subject</title>", html, StringComparison.Ordinal);
        Assert.Contains($"<a href=\"{WebOrigin}/platform/approvals\"", html, StringComparison.Ordinal);
        Assert.Contains($"<a href=\"{WebOrigin}/platform/approvals/requests/7\"", html, StringComparison.Ordinal);
        Assert.Contains("Sent by Rao &amp; Sons ERP. Replies to this email are not read.", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_FirstBlock_IsWhatTheInboxShowsBesideTheSubject()
    {
        Assert.Equal("Bill approval &#xB7; BL-0042", PreviewOf(new EmailFacts([new EmailFact("Kind of request", "Bill approval"), new EmailFact("Record", "BL-0042")]), new EmailNote("Note")));
        Assert.Equal("First &#xB7; Second", PreviewOf(new EmailList([new EmailListItem("First", "Detail", "/"), new EmailListItem("Second")])));
        Assert.Equal("Text", PreviewOf(new EmailParagraph("Text"), new EmailNote("Note")));
        Assert.Equal("Heading", PreviewOf(new EmailButton("Open", "/")));
        Assert.Equal("Heading", PreviewOf());
    }

    [Theory]
    [InlineData("Dewiride ERP", "D")]
    [InlineData(" rao & Sons ERP", "R")]
    [InlineData("élan ERP", "&#xC9;")]
    public void Render_NameOfTheSender_GivesTheMarkItsFirstLetter(string sender, string letter)
    {
        var html = TemplateOf(sender).Render("Subject", EveryBlock);

        Assert.Equal(letter, Mark().Match(html).Groups[1].Value);
    }

    [Fact]
    public void Render_ValuesThatHoldMarkup_AreEscapedEverywhere()
    {
        var html = _template.Render(Markup, new EmailContent(
            Markup,
            Markup,
            [
                new EmailParagraph(Markup),
                new EmailFacts([new EmailFact(Markup, Markup)]),
                new EmailList([new EmailListItem(Markup, Markup, "/platform/approvals"), new EmailListItem(Markup)]),
                new EmailButton(Markup, "/platform/approvals"),
                new EmailNote(Markup),
            ]));

        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(13, html.Split(EscapedMarkup).Length);
    }

    [Theory]
    [InlineData("/platform/approvals?box=mine&page=2", "/platform/approvals?box=mine&amp;page=2")]
    [InlineData("/\"onclick=\"alert(1)", "/&quot;onclick=&quot;alert(1)")]
    public void Render_PathWithCharactersOfHtml_StaysInsideItsAttribute(string path, string expected)
    {
        var html = _template.Render("Subject", new EmailContent("Area", "Heading", [new EmailButton("Open", path)]));

        Assert.Contains($"<a href=\"{WebOrigin}{expected}\" style=", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://example.org/")]
    [InlineData("platform/approvals")]
    [InlineData("")]
    [InlineData("//example.org")]
    [InlineData("/\\example.org")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/platform\n/approvals")]
    public void Render_LinkToAnywhereButAPageOfTheErp_Throws(string path)
    {
        Assert.Throws<ArgumentException>(() => _template.Render("Subject", new EmailContent("Area", "Heading", [new EmailButton("Open", path)])));
        Assert.Throws<ArgumentException>(() => _template.Render("Subject", new EmailContent("Area", "Heading", [new EmailList([new EmailListItem("Open", Path: path)])])));
    }

    [Fact]
    public void Render_AnyEmail_LoadsNothingFromAnywhere()
    {
        var html = _template.Render("Subject", EveryBlock);

        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<link", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("url(", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@import", html, StringComparison.OrdinalIgnoreCase);
        Assert.Equal([$"{WebOrigin}/platform/approvals", $"{WebOrigin}/platform/approvals/requests/7"], Addresses().Matches(html).Select(match => match.Value));
    }

    [Fact]
    public void Render_AnyEmail_LeavesDarkModeToTheMailProgram()
    {
        var html = _template.Render("Subject", EveryBlock);

        Assert.DoesNotContain("color-scheme", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data-ogs", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("gradient", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotMatch("border(-top|-bottom|-color)?:", html);
        Assert.All(
            Colours().Matches(html).Select(match => match.Value).Distinct(),
            colour => Assert.Contains(colour, new[] { EmailPalette.Page, EmailPalette.Line, EmailPalette.Text, EmailPalette.Muted, EmailPalette.Brand, EmailPalette.OnBrand }));
    }

    [Fact]
    public void Render_EveryBlock_StandsOnThePageOrTheBrandAlone()
    {
        var body = XDocument.Parse(Metas().Replace(_template.Render("Subject", EveryBlock), string.Empty)).Root!.Element("body")!;

        var grounds = body.Descendants("p").Concat(body.Descendants("h1")).Concat(body.Descendants("a"))
            .Select(text => text.Ancestors().First(element => element.Attribute("bgcolor") is not null).Attribute("bgcolor")!.Value);

        Assert.All(grounds, ground => Assert.Contains(ground, new[] { EmailPalette.Page, EmailPalette.Brand }));
        Assert.Equal(3, body.Descendants("td").Count(cell => cell.Attribute("bgcolor")?.Value == EmailPalette.Line));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Render_EveryBlock_IsWellFormedToEveryMailProgram(bool classicOutlook)
    {
        var html = Metas().Replace(_template.Render("Subject", EveryBlock), string.Empty);
        var read = classicOutlook ? OnlyForClassicOutlook().Replace(NotForClassicOutlook().Replace(html, string.Empty), "$1") : html;

        var body = XDocument.Parse(read).Root!.Element("body")!;

        Assert.Equal(["The button"], body.Descendants("td").Where(cell => cell.Element("a") is not null).Select(cell => cell.Value));
        Assert.All(body.Descendants("tr").Elements(), cell => Assert.Matches("^t[dh]$", cell.Name.LocalName));
    }

    [Fact]
    public void Render_EveryBlock_GivesEachLineHeightALength()
    {
        var html = _template.Render("Subject", EveryBlock);

        var heights = LineHeights().Matches(html).Select(match => match.Groups[1].Value).Distinct().ToList();

        Assert.NotEmpty(heights);
        Assert.All(heights, height => Assert.Matches("^([1-9][0-9]*px|0)$", height));
    }

    [Fact]
    public void Render_LayoutTables_AreHiddenFromScreenReadersAndTheFactsAreNot()
    {
        var html = _template.Render("Subject", EveryBlock);

        var tables = Tables().Matches(html).Select(match => match.Value).ToList();

        Assert.Single(tables, table => !table.Contains("role=\"presentation\"", StringComparison.Ordinal));
        Assert.Contains("<th scope=\"row\"", html, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"en-IN\">", html, StringComparison.Ordinal);
    }

    private static EmailTemplate TemplateOf(string sender) => new(
        Microsoft.Extensions.Options.Options.Create(new EmailOptions { Delivery = EmailDelivery.Microsoft365, SenderAddress = "erp@example.com", SenderName = sender }),
        Microsoft.Extensions.Options.Options.Create(new WebOriginOptions { WebOrigin = WebOrigin }));

    private string PreviewOf(params EmailBlock[] blocks) =>
        Hidden().Match(_template.Render("Subject", new EmailContent("Area", "Heading", blocks))).Groups[1].Value;

    [GeneratedRegex(@"https?://[^""\s<]+")]
    private static partial Regex Addresses();

    [GeneratedRegex("#[0-9A-Fa-f]{6}")]
    private static partial Regex Colours();

    [GeneratedRegex("<div style=\"display:none;\">(.*?)</div>")]
    private static partial Regex Hidden();

    [GeneratedRegex("line-height:([^;]+);")]
    private static partial Regex LineHeights();

    [GeneratedRegex("<p aria-hidden=\"true\"[^>]*>(.*?)</p>")]
    private static partial Regex Mark();

    [GeneratedRegex("<meta[^>]*>")]
    private static partial Regex Metas();

    [GeneratedRegex(@"<!--\[if mso\]>(.*?)<!\[endif\]-->", RegexOptions.Singleline)]
    private static partial Regex OnlyForClassicOutlook();

    [GeneratedRegex(@"<!--\[if !mso\]><!-->.*?<!--<!\[endif\]-->", RegexOptions.Singleline)]
    private static partial Regex NotForClassicOutlook();

    [GeneratedRegex("<table[^>]*>")]
    private static partial Regex Tables();
}
