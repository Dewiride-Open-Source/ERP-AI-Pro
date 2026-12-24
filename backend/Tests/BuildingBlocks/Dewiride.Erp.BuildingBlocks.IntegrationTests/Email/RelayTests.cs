using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Sending;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.BuildingBlocks.Jobs.Running;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email;

[Collection(EmailHolders.Name)]
public sealed class RelayTests
{
    [Fact]
    public async Task HandOverAsync_QueuedEmail_MakesOneRunUnderTheEmailsKeyAndNamesItOnTheEmail()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var id = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;

        var run = await emails.HandOverAsync(id);

        var made = Assert.Single(await emails.RunsOfAsync(id));
        Assert.Equal((run, SendEmailJob.Definition.Name, JobRunStatus.Pending), (made.Id, made.JobName, made.Status));
    }

    [Fact]
    public async Task HandOverAsync_StoppedBetweenTheEnqueueAndTheMark_MakesNoSecondRun()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var id = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;
        var first = await emails.HandOverAsync(id);
        await emails.QueryAsync((context, token) => context.Messages.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.RunId, (JobRunId?)null), token));

        var second = await emails.HandOverAsync(id);

        Assert.Equal(first, second);
        Assert.Single(await emails.RunsOfAsync(id));
    }

    [Fact]
    public async Task EnqueueDueAsync_FirstPassAfterAStart_HandsOverAnEmailNoAnnouncementReached()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        await using var other = await EmailsDatabase.CreateAsync();
        var id = (await other.QueueAsync(EmailsDatabase.Draft())).Value;

        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);

        Assert.NotNull((await emails.EmailAsync(id)).RunId);
    }

    [Fact]
    public async Task EnqueueDueAsync_EmailCommittedInThisProcessAfterAPass_IsHandedOverAtTheNextPoll()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);
        var inAUnit = (await emails.QueueInAUnitAsync(EmailsDatabase.Draft())).Value;
        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);
        var alone = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;

        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);

        Assert.NotNull((await emails.EmailAsync(inAUnit)).RunId);
        Assert.NotNull((await emails.EmailAsync(alone)).RunId);
    }

    [Fact]
    public async Task EnqueueDueAsync_EmailAnotherProcessQueued_WaitsForTheFullPassInsteadOfBeingReadAtEveryPoll()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        await using var other = await EmailsDatabase.CreateAsync();
        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);
        var id = (await other.QueueAsync(EmailsDatabase.Draft())).Value;

        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);
        var beforeTheFullPass = (await emails.EmailAsync(id)).RunId;
        emails.Clock.Advance(EmailRelay.FullPassInterval);
        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);

        Assert.Null(beforeTheFullPass);
        Assert.NotNull((await emails.EmailAsync(id)).RunId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EnqueueDueAsync_EmailAnotherProcessQueuedAndThisOneAsksFor_IsHandedOverAtTheNextPoll(bool inAUnit)
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        await using var other = await EmailsDatabase.CreateAsync();
        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);
        var draft = EmailsDatabase.Draft();
        var id = (await other.QueueAsync(draft)).Value;

        var found = await (inAUnit ? emails.QueueInAUnitAsync(draft) : emails.QueueAsync(draft));
        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);

        Assert.Equal(id, found.Value);
        Assert.NotNull((await emails.EmailAsync(id)).RunId);
    }

    [Fact]
    public async Task EnqueueDueAsync_PassThatFailed_IsMadeAgainAtTheNextPoll()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var id = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;
        await using var scope = emails.Services.CreateAsyncScope();
        var queue = scope.ServiceProvider.GetRequiredService<IJobQueue>();
        var conflicting = await queue.EnqueueAsync<SendEmailJob, EmailToSend>(new EmailToSend(Guid.CreateVersion7()), EmailRelay.KeyOf(id), TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidOperationException>(() => emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken));
        await emails.QueryJobsAsync((context, token) => context.Runs.Where(r => r.Id == conflicting).ExecuteUpdateAsync(s => s.SetProperty(r => r.Payload, JobPayloads.Serialize(new EmailToSend(id.Value))), token));

        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);

        Assert.Equal(conflicting, (await emails.EmailAsync(id)).RunId);
    }

    [Fact]
    public async Task EnqueueDueAsync_MoreEmailsThanAPage_HandsThemAllOver()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var ids = new List<EmailMessageId>();
        await emails.RunUnitAsync(async (context, queue, token) =>
        {
            for (var number = 0; number <= EmailRelay.BatchSize; number++)
            {
                ids.Add((await queue.QueueAsync(context, EmailsDatabase.Draft(), token)).Value);
            }

            return Result.Success("queued");
        });

        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);

        Assert.Equal(ids.Count, await emails.QueryAsync((context, token) => context.Messages.CountAsync(m => ids.Contains(m.Id) && m.RunId != null, token)));
    }

    // The clock never moves, so only the commit's announcement can hand the email over and only the enqueue's can run it.
    [Fact]
    public async Task ExecuteAsync_EmailCommitted_IsSentWithoutWaitingForAPollInterval()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        await emails.Relay.EnqueueDueAsync(TestContext.Current.CancellationToken);
        var service = emails.Services.GetServices<IHostedService>().OfType<JobRunnerService>().Single();
        await service.StartAsync(TestContext.Current.CancellationToken);
        emails.Lifetime.NotifyStarted();

        var id = (await emails.QueueInAUnitAsync(EmailsDatabase.Draft())).Value;
        await WaitUntilSentAsync(emails, id);
        await service.StopAsync(CancellationToken.None);

        Assert.Single(emails.MailService.Given, email => email.Id == id);
    }

    private static async Task WaitUntilSentAsync(EmailsDatabase emails, EmailMessageId id)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        limit.CancelAfter(TimeSpan.FromMinutes(1));
        while ((await emails.EmailAsync(id)).SentAt is null)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(20), limit.Token);
        }
    }
}
