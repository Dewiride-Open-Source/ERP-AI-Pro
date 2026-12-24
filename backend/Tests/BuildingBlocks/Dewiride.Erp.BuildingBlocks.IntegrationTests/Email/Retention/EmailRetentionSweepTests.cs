using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Retention;
using Dewiride.Erp.BuildingBlocks.Jobs;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email.Retention;

// A sweep deletes every old email of the per-process test database, not only its own test's. These emails are queued in 2001 and
// every sweep's clock is set before 2003, while the other tests queue theirs in 2026, so no sweep here reaches another test's.
[Collection(EmailHolders.Name)]
public sealed class EmailRetentionSweepTests
{
    private static readonly DateTimeOffset LongAgo = new(2001, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task SweepAsync_EmailsOlderThanTheRetention_AreDeletedSentOrNotAndTheRestKept()
    {
        await using var emails = await EmailsDatabase.CreateAsync(start: LongAgo);
        var (sent, _, _) = await emails.QueueAndRunAsync();
        var unsent = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;
        emails.Clock.Advance(TimeSpan.FromTicks(1));
        var kept = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;
        emails.Clock.Advance(emails.Services.GetRequiredService<IOptions<JobsOptions>>().Value.FinishedRunRetention);

        await SweepAsync(emails);

        Assert.Equal([kept], await KeptAsync(emails, [sent, unsent, kept]));
    }

    [Fact]
    public async Task SweepAsync_MoreEmailsThanAStatementDeletes_DeletesThemAll()
    {
        await using var emails = await EmailsDatabase.CreateAsync(start: LongAgo);
        var ids = new List<EmailMessageId>();
        await emails.RunUnitAsync(async (context, queue, token) =>
        {
            for (var number = 0; number <= EmailRetentionSweep.BatchSize; number++)
            {
                ids.Add((await queue.QueueAsync(context, EmailsDatabase.Draft(), token)).Value);
            }

            return Result.Success("queued");
        });
        emails.Clock.Advance(TimeSpan.FromDays(500));

        await SweepAsync(emails);

        Assert.Empty(await KeptAsync(emails, ids));
    }

    private static async Task SweepAsync(EmailsDatabase emails)
    {
        await using var scope = emails.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<EmailRetentionSweep>().SweepAsync(TestContext.Current.CancellationToken);
    }

    private static Task<List<EmailMessageId>> KeptAsync(EmailsDatabase emails, IReadOnlyList<EmailMessageId> ids) =>
        emails.QueryAsync((context, token) => context.Messages.Where(m => ids.Contains(m.Id)).Select(m => m.Id).ToListAsync(token));
}
