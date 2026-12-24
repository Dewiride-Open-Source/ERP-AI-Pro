using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Attachments;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email.Log;

// Every test marks its emails with a stamp of its own and lists by it, because the table holds the emails of every test.
[Collection(EmailHolders.Name)]
public sealed class EmailListTests
{
    [Fact]
    public async Task ListAsync_WithoutASort_AnswersTheNewestFirstAndInPages()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var stamp = TestFiles.Stamp();
        var ids = await QueueApartAsync(emails, stamp, 3);

        var first = (await ListAsync(emails, Text(stamp), pageSize: 2)).Value;
        var second = (await ListAsync(emails, Text(stamp), page: 2, pageSize: 2)).Value;

        Assert.Equal(3, first.TotalCount);
        Assert.Equal([ids[2], ids[1]], first.Items.Select(email => email.Id));
        Assert.Equal([ids[0]], second.Items.Select(email => email.Id));
    }

    [Fact]
    public async Task ListAsync_SortedByWhenTheyWereQueuedOrSent_AnswersInThatOrder()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var stamp = TestFiles.Stamp();
        var ids = await QueueApartAsync(emails, stamp, 2);
        foreach (var id in ids.Reverse())
        {
            await emails.RunAsync(await emails.HandOverAsync(id));
            emails.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        Assert.Equal([ids[0], ids[1]], await IdsAsync(emails, Text(stamp), "queuedAt:asc"));
        Assert.Equal([ids[1], ids[0]], await IdsAsync(emails, Text(stamp), "sentAt:asc"));
        Assert.Equal([ids[0], ids[1]], await IdsAsync(emails, Text(stamp), "sentAt:desc"));
    }

    [Fact]
    public async Task ListAsync_SentOrNot_AnswersOnlyThose()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var stamp = TestFiles.Stamp();
        var (sent, _, _) = await emails.QueueAndRunAsync(EmailsDatabase.Draft() with { Subject = $"Sent {stamp}" });
        emails.Clock.Advance(TimeSpan.FromMinutes(1));
        var waiting = (await emails.QueueAsync(EmailsDatabase.Draft() with { Subject = $"Waiting {stamp}" })).Value;

        Assert.Equal([sent], await IdsAsync(emails, $"{Text(stamp)};sent:eq:true"));
        Assert.Equal([waiting], await IdsAsync(emails, $"{Text(stamp)};sent:in:false"));
        Assert.Equal([waiting, sent], await IdsAsync(emails, $"{Text(stamp)};sent:in:true|false"));
    }

    [Fact]
    public async Task ListAsync_QueuedWithinSomeTime_AnswersOnlyThose()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var stamp = TestFiles.Stamp();
        var start = emails.Clock.GetUtcNow();
        var ids = await QueueApartAsync(emails, stamp, 3);

        var within = await IdsAsync(emails, $"{Text(stamp)};queuedAt:gte:{Value(start.AddMinutes(1))};queuedAt:lt:{Value(start.AddMinutes(2))}");

        Assert.Equal([ids[1]], within);
    }

    [Fact]
    public async Task ListAsync_TextOfASubjectANameOrAnAddress_FindsTheEmailWhateverTheCase()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var stamp = TestFiles.Stamp();
        var bySubject = (await emails.QueueAsync(EmailsDatabase.Draft() with { Subject = $"Findable {stamp}" })).Value;
        var byName = (await emails.QueueAsync(EmailsDatabase.Draft() with { Recipients = [EmailsDatabase.Asha, new EmailRecipient($"Findable {stamp}", "ravi@example.com")] })).Value;
        var byAddress = (await emails.QueueAsync(EmailsDatabase.Draft() with { Recipients = [new EmailRecipient("Ravi Menon", $"findable.{stamp}@example.com")] })).Value;

        Assert.Equivalent(new[] { bySubject, byName, byAddress }, await IdsAsync(emails, Text(stamp.ToUpperInvariant())), strict: true);
        Assert.Equivalent(new[] { bySubject, byName }, await IdsAsync(emails, Text($"FINDABLE {stamp}")), strict: true);
        Assert.Equal([byAddress], await IdsAsync(emails, Text($"FINDABLE.{stamp}@EXAMPLE")));
    }

    [Theory]
    [InlineData("%")]
    [InlineData("[a-z]")]
    [InlineData("_")]
    public async Task ListAsync_TextWithAWildcard_IsFoundAsItIsWritten(string wildcard)
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var stamp = TestFiles.Stamp();
        await emails.QueueAsync(EmailsDatabase.Draft() with { Subject = $"Sample a {stamp}" });
        var literal = (await emails.QueueAsync(EmailsDatabase.Draft() with { Subject = $"Sample {wildcard} {stamp}" })).Value;

        Assert.Equal([literal], await IdsAsync(emails, Text($"{wildcard} {stamp}")));
    }

    [Theory]
    [InlineData("subject:asc", null, QueryErrors.InvalidField)]
    [InlineData(null, "html:contains:salary", QueryErrors.InvalidField)]
    [InlineData(null, "text:eq:salary", QueryErrors.InvalidOperator)]
    public async Task ListAsync_FieldOrOperatorTheListDoesNotOffer_IsRefused(string? sort, string? filter, string code)
    {
        await using var emails = await EmailsDatabase.CreateAsync();

        var refused = await ListAsync(emails, filter, sort);

        Assert.Equal(code, refused.Error!.Code);
    }

    private static string Text(string text) => $"text:contains:{Uri.EscapeDataString(text)}";

    private static string Value(DateTimeOffset instant) => Uri.EscapeDataString(instant.ToString("O", CultureInfo.InvariantCulture));

    private static async Task<IReadOnlyList<EmailMessageId>> QueueApartAsync(EmailsDatabase emails, string stamp, int count)
    {
        var ids = new List<EmailMessageId>();
        for (var number = 1; number <= count; number++)
        {
            ids.Add((await emails.QueueAsync(EmailsDatabase.Draft() with { Subject = $"Sample {number} {stamp}" })).Value);
            emails.Clock.Advance(TimeSpan.FromMinutes(1));
        }

        return ids;
    }

    private static Task<Result<PagedResult<EmailDetails>>> ListAsync(EmailsDatabase emails, string? filter, string? sort = null, int page = 1, int pageSize = 10)
    {
        var request = ListRequest.Parse(page, pageSize, sort, filter).Value;

        return emails.LogAsync((log, token) => log.ListAsync(request, token));
    }

    private static async Task<IReadOnlyList<EmailMessageId>> IdsAsync(EmailsDatabase emails, string filter, string? sort = null) =>
        [.. (await ListAsync(emails, filter, sort)).Value.Items.Select(email => email.Id)];
}
