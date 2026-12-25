using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Queueing;

public sealed class EmailDraftTests
{
    private static readonly EmailDraft WellFormed = new(
        "platform.approvals.decision-waiting",
        "2026-12-24:7",
        [new EmailRecipient("Asha Rao", "asha@example.com")],
        "A request waits for you",
        new EmailContent("Approvals", "A request waits for you", [new EmailParagraph("Please decide it.")]));

    public static TheoryData<string, string> WrongDrafts { get; } = new()
    {
        { "kind", "must be three lower-case kebab segments" },
        { "key", "is 1 to 200 letters, digits" },
        { "key with an address", "built from ids and dates" },
        { "nobody", "goes to 0 people" },
        { "too many", $"an email goes to 1 to {EmailDraft.MaxRecipients}" },
    };

    [Fact]
    public void EnsureWellFormed_WellFormedDraft_Accepts()
    {
        WellFormed.EnsureWellFormed();
    }

    [Theory]
    [MemberData(nameof(WrongDrafts))]
    public void EnsureWellFormed_WrongDraft_ThrowsSayingWhat(string mistake, string expected)
    {
        var draft = mistake switch
        {
            "kind" => WellFormed with { Kind = "Approvals.Waiting" },
            "key" => WellFormed with { Key = string.Empty },
            "key with an address" => WellFormed with { Key = "asha@example.com" },
            "nobody" => WellFormed with { Recipients = [] },
            _ => WellFormed with { Recipients = [.. Enumerable.Range(0, EmailDraft.MaxRecipients + 1).Select(n => new EmailRecipient($"Person {n}", $"person-{n}@example.com"))] },
        };

        var refusal = Assert.Throws<ArgumentException>(draft.EnsureWellFormed);

        Assert.Contains(expected, refusal.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(" ", "Area", "Heading")]
    [InlineData("Subject", " ", "Heading")]
    [InlineData("Subject", "Area", " ")]
    public void EnsureWellFormed_NothingToRead_Throws(string subject, string area, string heading)
    {
        var draft = WellFormed with { Subject = subject, Content = new EmailContent(area, heading, []) };

        Assert.Throws<ArgumentException>(draft.EnsureWellFormed);
    }

    [Fact]
    public void EnsureWellFormed_KeyThatIsNotOne_IsNeverRepeatedInTheMessage()
    {
        var draft = WellFormed with { Key = "asha@example.com" };

        var refusal = Assert.Throws<ArgumentException>(draft.EnsureWellFormed);

        Assert.DoesNotContain("asha", refusal.Message, StringComparison.Ordinal);
    }
}
