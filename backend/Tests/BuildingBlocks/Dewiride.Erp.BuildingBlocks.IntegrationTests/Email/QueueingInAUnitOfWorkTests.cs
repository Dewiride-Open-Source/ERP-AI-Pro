using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample;
using Dewiride.Erp.BuildingBlocks.Jobs.Persistence;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email;

[Collection(EmailHolders.Name)]
public sealed class QueueingInAUnitOfWorkTests
{
    [Fact]
    public async Task QueueAsync_CommittedChange_SavesTheEmailWithIt()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        EmailRecipient[] people = [EmailsDatabase.Asha, new EmailRecipient("रवि \"R\" मेनन", "ravi@example.com")];
        var draft = EmailsDatabase.Draft() with { Recipients = people, Subject = "₹ 1,20,000\r\nwaits for you" };
        var sample = Sample(emails);

        var queued = await emails.RunUnitAsync((context, queue, token) =>
        {
            context.Samples.Add(sample);

            return queue.QueueAsync(context, draft, token);
        });

        var email = await emails.EmailAsync(queued.Value);
        Assert.Equal((EmailsDatabase.Kind, draft.Key), (email.Kind, email.Key));
        Assert.Equal(people, email.Recipients);
        Assert.Equal("₹ 1,20,000 waits for you", email.Subject);
        Assert.Contains($"<a href=\"{EmailsDatabase.WebOrigin}/samples/7\"", email.Html, StringComparison.Ordinal);
        Assert.Contains($"Sent by {EmailsDatabase.Sender.Name}.", email.Html, StringComparison.Ordinal);
        Assert.Equal(emails.Clock.GetUtcNow(), email.QueuedAt);
        Assert.Empty(email.Attachments);
        Assert.Null(email.RunId);
        Assert.Null(email.SentAt);
        Assert.True(await SampleExistsAsync(emails, sample.Id));
    }

    [Fact]
    public async Task QueueAsync_RefusedChange_SavesNoEmail()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var draft = EmailsDatabase.Draft();
        var sample = Sample(emails);

        var refused = await emails.RunUnitAsync(async (context, queue, token) =>
        {
            context.Samples.Add(sample);
            var queued = await queue.QueueAsync(context, draft, token);
            Assert.True(queued.IsSuccess);
            await context.SaveChangesAsync(token);

            return Result.Fail<EmailMessageId>(Error.Failure("test.refused", "The test refuses the change."));
        });

        Assert.True(refused.IsFailure);
        Assert.Empty(await emails.EmailsOfAsync(draft.Key));
        Assert.False(await SampleExistsAsync(emails, sample.Id));
    }

    [Fact]
    public async Task QueueAsync_SameKindAndKeyTwiceInOneUnit_QueuesOneEmail()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var draft = EmailsDatabase.Draft();
        EmailMessageId? first = null;

        var second = await emails.RunUnitAsync(async (context, queue, token) =>
        {
            first = (await queue.QueueAsync(context, draft, token)).Value;

            return await queue.QueueAsync(context, draft with { Key = draft.Key.ToUpperInvariant(), Subject = "Another subject" }, token);
        });

        Assert.Equal(first, second.Value);
        Assert.Equal(draft.Subject, Assert.Single(await emails.EmailsOfAsync(draft.Key)).Subject);
    }

    [Fact]
    public async Task QueueAsync_SameKindAndKeyInALaterUnit_AnswersTheEmailAlreadySent()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var draft = EmailsDatabase.Draft();
        var first = (await emails.QueueInAUnitAsync(draft)).Value;
        await emails.RunAsync(await emails.HandOverAsync(first));

        var second = await emails.QueueInAUnitAsync(draft);

        Assert.Equal(first, second.Value);
        Assert.NotNull(Assert.Single(await emails.EmailsOfAsync(draft.Key)).SentAt);
    }

    [Fact]
    public async Task QueueAsync_SameKindAndKeyQueuedElsewhereMeanwhile_RefusesTheChangeAsAConflict()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var draft = EmailsDatabase.Draft();
        Result<EmailMessageId>? elsewhere = null;

        var refused = await emails.RunUnitAsync(async (context, queue, token) =>
        {
            var queued = await queue.QueueAsync(context, draft, token);
            elsewhere = await emails.QueueAsync(draft);

            return queued;
        });

        Assert.Equal(EfUnitOfWork.ConcurrencyConflictCode, refused.Error!.Code);
        Assert.Equal(elsewhere!.Value, Assert.Single(await emails.EmailsOfAsync(draft.Key)).Id);
    }

    [Fact]
    public async Task QueueAsync_OutsideAUnitOfWork_Throws()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        await using var scope = emails.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();

        var refusal = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            scope.ServiceProvider.GetRequiredService<IEmails>().QueueAsync(context, EmailsDatabase.Draft(), TestContext.Current.CancellationToken));

        Assert.Contains("outside a unit of work", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task QueueAsync_ContextWithoutTheTable_ThrowsSayingWhatToDeclare()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        await using var scope = emails.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<JobsDbContext>();

        var refusal = await Assert.ThrowsAsync<InvalidOperationException>(() => context.Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync(token);
            await scope.ServiceProvider.GetRequiredService<IEmails>().QueueAsync(context, EmailsDatabase.Draft(), token);
        }, TestContext.Current.CancellationToken));

        Assert.Contains("DbSet<EmailMessage> EmailMessages", refusal.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task QueueAsync_EmailsNotSetUp_RefusesAndSavesNothing()
    {
        await using var emails = await EmailsDatabase.CreateAsync(EmailDelivery.None);
        var draft = EmailsDatabase.Draft();

        var refused = await emails.QueueInAUnitAsync(draft);

        Assert.Equal(EmailErrors.NotSetUp, refused.Error);
        Assert.Empty(await emails.EmailsOfAsync(draft.Key));
    }

    private static SampleAggregate Sample(EmailsDatabase emails) =>
        new(SampleId.Create(), "Emailed", new Money(100m, Currency.Inr), new SampleAddress("1 Test Road", "Jaipur"), emails.Clock.GetUtcNow());

    private static async Task<bool> SampleExistsAsync(EmailsDatabase emails, SampleId id)
    {
        await using var scope = emails.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<SampleDbContext>().Samples.AnyAsync(s => s.Id == id, TestContext.Current.CancellationToken);
    }
}
