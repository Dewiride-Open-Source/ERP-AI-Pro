using System.Text.RegularExpressions;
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

    private readonly EmailTemplate _template = new(
        Microsoft.Extensions.Options.Options.Create(new EmailOptions { Delivery = EmailDelivery.Folder, SenderAddress = "erp@example.com", SenderName = "Rao & Sons ERP" }),
        Microsoft.Extensions.Options.Options.Create(new WebOriginOptions { WebOrigin = WebOrigin }));

    [Fact]
    public void Render_EveryBlock_WritesEachValueOnce()
    {
        var html = _template.Render("The subject", new EmailContent(
            "The heading",
            [
                new EmailParagraph("The paragraph"),
                new EmailFacts([new EmailFact("The label", "The value")]),
                new EmailList([new EmailListItem("The item", "The detail", "/platform/approvals")]),
                new EmailButton("The button", "/platform/approvals/requests/7"),
                new EmailNote("The note"),
            ]));

        Assert.All(
            ["The subject", "The heading", "The paragraph", "The label", "The value", "The item", "The detail", "The button", "The note"],
            text => Assert.Equal(2, html.Split(text).Length));
        Assert.Contains("<title>The subject</title>", html, StringComparison.Ordinal);
        Assert.Contains($"<a href=\"{WebOrigin}/platform/approvals\"", html, StringComparison.Ordinal);
        Assert.Contains($"<a href=\"{WebOrigin}/platform/approvals/requests/7\"", html, StringComparison.Ordinal);
        Assert.Contains("Sent by Rao &amp; Sons ERP. Replies to this email are not read.", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Render_ValuesThatHoldMarkup_AreEscapedEverywhere()
    {
        var html = _template.Render(Markup, new EmailContent(
            Markup,
            [
                new EmailParagraph(Markup),
                new EmailFacts([new EmailFact(Markup, Markup)]),
                new EmailList([new EmailListItem(Markup, Markup, "/platform/approvals"), new EmailListItem(Markup)]),
                new EmailButton(Markup, "/platform/approvals"),
                new EmailNote(Markup),
            ]));

        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(11, html.Split(EscapedMarkup).Length);
    }

    [Theory]
    [InlineData("/platform/approvals?box=mine&page=2", "/platform/approvals?box=mine&amp;page=2")]
    [InlineData("/\"onclick=\"alert(1)", "/&quot;onclick=&quot;alert(1)")]
    public void Render_PathWithCharactersOfHtml_StaysInsideItsAttribute(string path, string expected)
    {
        var html = _template.Render("Subject", new EmailContent("Heading", [new EmailButton("Open", path)]));

        Assert.Contains($"<a href=\"{WebOrigin}{expected}\" class=", html, StringComparison.Ordinal);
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
        Assert.Throws<ArgumentException>(() => _template.Render("Subject", new EmailContent("Heading", [new EmailButton("Open", path)])));
        Assert.Throws<ArgumentException>(() => _template.Render("Subject", new EmailContent("Heading", [new EmailList([new EmailListItem("Open", Path: path)])])));
    }

    [Fact]
    public void Render_AnyEmail_LoadsNothingFromAnywhere()
    {
        var html = _template.Render("Subject", new EmailContent("Heading", [new EmailParagraph("Text"), new EmailButton("Open", "/platform/approvals")]));

        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<img", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<link", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("url(", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("@import", html, StringComparison.OrdinalIgnoreCase);
        Assert.Equal([$"{WebOrigin}/platform/approvals"], Addresses().Matches(html).Select(match => match.Value));
    }

    [Fact]
    public void Render_EveryColouredClass_HasARuleForDarkModeInBothForms()
    {
        var html = _template.Render("Subject", new EmailContent(
            "Heading",
            [new EmailFacts([new EmailFact("Label", "Value")]), new EmailList([new EmailListItem("Item", "Detail", "/")]), new EmailButton("Open", "/")]));

        var classes = ClassNames().Matches(html).SelectMany(match => match.Groups[1].Value.Split(' ')).Distinct().ToList();

        Assert.Equal(["button", "button-text", "card", "line", "link", "muted", "page", "text"], classes.Order(StringComparer.Ordinal));
        Assert.All(classes, name => Assert.Matches($@"\.{name}(,[^{{]*)? {{ (background-|border-)?color: #[0-9A-F]{{6}} !important; }}", html));
        Assert.All(classes.Except(["line"]), name => Assert.Matches($@"\[data-ogs[bc]\] \.{name} {{", html));
    }

    [Fact]
    public void Render_LayoutTables_AreHiddenFromScreenReadersAndTheFactsAreNot()
    {
        var html = _template.Render("Subject", new EmailContent("Heading", [new EmailFacts([new EmailFact("Label", "Value")]), new EmailButton("Open", "/")]));

        var tables = Tables().Matches(html).Select(match => match.Value).ToList();

        Assert.Single(tables, table => !table.Contains("role=\"presentation\"", StringComparison.Ordinal));
        Assert.Contains("<th scope=\"row\"", html, StringComparison.Ordinal);
        Assert.Contains("<html lang=\"en-IN\">", html, StringComparison.Ordinal);
    }

    [GeneratedRegex(@"https?://[^""\s<]+")]
    private static partial Regex Addresses();

    [GeneratedRegex(@"class=""([^""]+)""")]
    private static partial Regex ClassNames();

    [GeneratedRegex(@"<table[^>]*>")]
    private static partial Regex Tables();
}
