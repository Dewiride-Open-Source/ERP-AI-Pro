using System.Text;
using System.Text.RegularExpressions;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Delivery;

public sealed partial class FolderEmailTransportTests : IDisposable
{
    private const string Html = "<!DOCTYPE html>\n<html lang=\"en-IN\"><body><p>&#x20B9; 1,20,000</p></body></html>\n";

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("erp-emails-");

    private readonly FakeLogger<FolderEmailTransport> _logger = new();

    private readonly FolderEmailTransport _transport;

    public FolderEmailTransportTests()
    {
        _transport = new FolderEmailTransport(new EmailFolder(Folder), new FakeTimeProvider(new DateTimeOffset(2026, 12, 24, 9, 30, 5, TimeSpan.Zero)), _logger);
    }

    private string Folder => Path.Combine(_root.FullName, "Emails");

    public void Dispose() => _root.Delete(recursive: true);

    [Fact]
    public async Task SendAsync_FirstEmail_MakesTheFolderAndLeavesOneFileNamedByTheTimeAndTheSubject()
    {
        var email = Email("Invoice 7 is ready");

        var sent = await _transport.SendAsync(email, TestContext.Current.CancellationToken);

        Assert.True(sent.IsSuccess);
        var file = Assert.Single(new DirectoryInfo(Folder).GetFileSystemInfos());
        Assert.Equal($"2026-12-24 09-30-05 Invoice 7 is ready {email.Id.Value.ToString("N")[^8..]}.eml", file.Name);
        Assert.Equal($"Wrote the email {email.Id.Value} into {Folder}", Assert.Single(_logger.Collector.GetSnapshot()).Message);
    }

    [Fact]
    public async Task SendAsync_AnyEmail_WritesWhatAMailProgramShows()
    {
        var email = Email("₹ 1,20,000 waits for you") with { Recipients = [new EmailRecipient("Asha Rao", "asha@example.com"), new EmailRecipient("Ravi Menon", "ravi@example.com")] };

        await _transport.SendAsync(email, TestContext.Current.CancellationToken);

        var (headers, body) = await ReadAsync();
        Assert.Contains("From: \"Test ERP\" <erp@example.com>", headers, StringComparison.Ordinal);
        Assert.Contains("To: \"Asha Rao\" <asha@example.com>, \"Ravi Menon\" <ravi@example.com>", headers, StringComparison.Ordinal);
        Assert.Equal(email.Subject, Subject(headers));
        Assert.Contains("Content-Type: text/html; charset=utf-8", headers, StringComparison.Ordinal);
        Assert.Equal(Html, Encoding.UTF8.GetString(Convert.FromBase64String(body)));
    }

    [Fact]
    public async Task SendAsync_EmailWithAttachments_WritesThemIntoTheFile()
    {
        var content = Encoding.UTF8.GetBytes("The terms");

        await _transport.SendAsync(Email("Terms") with { Attachments = [new OutgoingAttachment("terms.txt", "text/plain", content)] }, TestContext.Current.CancellationToken);

        var (headers, body) = await ReadAsync();
        Assert.Contains("Content-Type: multipart/mixed;", headers, StringComparison.Ordinal);
        Assert.Contains("Content-Type: text/plain; name=terms.txt", body, StringComparison.Ordinal);
        Assert.Contains("Content-Disposition: attachment", body, StringComparison.Ordinal);
        Assert.Contains(Convert.ToBase64String(content), body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Invoice INV/26-27/0001", "Invoice INV-26-27-0001")]
    [InlineData("../../escape", "-..-escape")]
    [InlineData("Ends with a dot. ", "Ends with a dot")]
    public async Task SendAsync_SubjectThatIsNoFileName_StaysInsideTheFolder(string subject, string expected)
    {
        await _transport.SendAsync(Email(subject), TestContext.Current.CancellationToken);

        var file = Assert.Single(new DirectoryInfo(Folder).GetFiles("*", SearchOption.AllDirectories));
        Assert.StartsWith($"2026-12-24 09-30-05 {expected} ", file.Name, StringComparison.Ordinal);
        Assert.Empty(_root.GetFiles());
    }

    [Fact]
    public async Task SendAsync_LongestSubject_IsCutToAFileName()
    {
        await _transport.SendAsync(Email(new string('a', EmailMessage.SubjectMaxLength)), TestContext.Current.CancellationToken);

        Assert.InRange(Assert.Single(Directory.GetFiles(Folder)).Length - Folder.Length, 80, 130);
    }

    [Fact]
    public async Task SendAsync_TwoEmailsOfOneSubjectInOneSecond_WritesTwoFiles()
    {
        await _transport.SendAsync(Email("Invoice 7"), TestContext.Current.CancellationToken);
        await _transport.SendAsync(Email("Invoice 7"), TestContext.Current.CancellationToken);

        Assert.Equal(2, Directory.GetFiles(Folder).Length);
    }

    [Fact]
    public async Task SendAsync_Stopped_LeavesNothingBehind()
    {
        using var stopped = new CancellationTokenSource();
        await stopped.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _transport.SendAsync(Email("Invoice 7"), stopped.Token));

        Assert.Empty(new DirectoryInfo(Folder).GetFileSystemInfos());
    }

    private static OutgoingEmail Email(string subject) =>
        new(EmailMessageId.Create(), new EmailSender("Test ERP", "erp@example.com"), [new EmailRecipient("Asha Rao", "asha@example.com")], subject, Html, []);

    private static string Subject(string headers)
    {
        var words = EncodedWords().Matches(SubjectLine().Match(headers).Value);

        return Encoding.UTF8.GetString([.. words.SelectMany(word => Convert.FromBase64String(word.Groups[1].Value))]);
    }

    // The headers unfolded, one a line, and everything after them.
    private async Task<(string Headers, string Body)> ReadAsync()
    {
        var text = await File.ReadAllTextAsync(Assert.Single(Directory.GetFiles(Folder)), TestContext.Current.CancellationToken);
        var end = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);

        return (Folds().Replace(text[..end], " "), text[end..].Trim());
    }

    [GeneratedRegex(@"\r\n[ \t]+")]
    private static partial Regex Folds();

    [GeneratedRegex(@"^Subject: .*$", RegexOptions.Multiline)]
    private static partial Regex SubjectLine();

    [GeneratedRegex(@"=\?utf-8\?B\?([^?]*)\?=")]
    private static partial Regex EncodedWords();
}
