using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Email.Sending;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Attachments;
using Dewiride.Erp.BuildingBlocks.Jobs.Administration;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Testing.Jobs;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email.Log;

[Collection(EmailHolders.Name)]
public sealed class EmailStateTests
{
    private static readonly Error ServiceBusy = Error.Unavailable("email.service-unavailable", "The mail service cannot take emails now.");

    private static readonly Error Refused = Error.Failure("email.refused", "The mail service refused this email.");

    [Fact]
    public async Task GetAsync_EmailOnItsWay_WaitsUntilItIsSent()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var file = await emails.UploadAsync("invoice.pdf", TestFiles.PdfType, TestFiles.Pdf(64));
        var draft = EmailsDatabase.Draft() with { Attachments = [file] };
        var id = (await emails.QueueAsync(draft)).Value;

        var queued = await GetAsync(emails, id);
        var run = await emails.HandOverAsync(id);
        var handedOver = await GetAsync(emails, id);
        await emails.RunAsync(run);
        var sent = await GetAsync(emails, id);

        Assert.Equal((EmailState.Waiting, null, null, null), (queued.State, queued.SentAt, queued.NextTryAt, queued.Problem));
        Assert.Equal((EmailState.Waiting, null, null, null), (handedOver.State, handedOver.SentAt, handedOver.NextTryAt, handedOver.Problem));
        Assert.Equal((EmailState.Sent, emails.Clock.GetUtcNow(), null, null), (sent.State, sent.SentAt, sent.NextTryAt, sent.Problem));
        Assert.Equal((EmailsDatabase.Kind, draft.Subject, 1, emails.Clock.GetUtcNow()), (sent.Kind, sent.Subject, sent.AttachmentCount, sent.QueuedAt));
        Assert.Equal([EmailsDatabase.Asha], sent.Recipients);
    }

    [Fact]
    public async Task GetAsync_MailServiceBusy_WaitsWithTheNextTryAndTheReason()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        emails.MailService.AnswerNext(Result.Fail(ServiceBusy));

        var (id, _, _) = await emails.QueueAndRunAsync();

        var email = await GetAsync(emails, id);
        Assert.Equal(EmailState.Waiting, email.State);
        Assert.Equal(emails.Clock.GetUtcNow() + SendEmailJob.Definition.Retry.FirstDelay, email.NextTryAt);
        Assert.Equal((ServiceBusy.Code, ServiceBusy.Message), (email.Problem!.Code, email.Problem.Message));
    }

    [Fact]
    public async Task GetAsync_MailServiceRefusedTheEmail_FailedWithTheReason()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        emails.MailService.AnswerNext(Result.Fail(Refused));

        var (id, _, _) = await emails.QueueAndRunAsync();

        var email = await GetAsync(emails, id);
        Assert.Equal((EmailState.Failed, null), (email.State, email.NextTryAt));
        Assert.Equal((Refused.Code, Refused.Message), (email.Problem!.Code, email.Problem.Message));
    }

    [Fact]
    public async Task GetAsync_RunStoppedByAnAdministrator_FailedSayingSo()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var id = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;
        await StopAsync(emails, await emails.HandOverAsync(id));

        var email = await GetAsync(emails, id);

        Assert.Equal((EmailState.Failed, EmailErrors.Stopped), (email.State, email.Problem));
    }

    [Fact]
    public async Task GetAsync_RunUnderWay_WaitsWithoutANextTry()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var id = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;
        var run = await JobRunSeeder.SeedAsync(emails.Services, new JobRunSeed(SendEmailJob.Definition.Name, EmailRelay.KeyOf(id), JobRunStatus.Running), TestContext.Current.CancellationToken);
        await NameRunAsync(emails, id, run);

        var email = await GetAsync(emails, id);

        Assert.Equal((EmailState.Waiting, null, null), (email.State, email.NextTryAt, email.Problem));
        Assert.Equal(EmailErrors.NotResendable, (await SendAgainAsync(emails, id)).Error);
    }

    [Fact]
    public async Task GetAsync_RunThatIsGone_FailedWithoutAReasonAndCannotBeSentAgain()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var id = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;
        await NameRunAsync(emails, id, JobRunId.Create());

        var email = await GetAsync(emails, id);

        Assert.Equal((EmailState.Failed, null, null), (email.State, email.NextTryAt, email.Problem));
        Assert.Equal(EmailErrors.NotResendable, (await SendAgainAsync(emails, id)).Error);
    }

    [Fact]
    public async Task ListAsync_EmailsInEveryState_AnswersEachWithItsOwn()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var stamp = TestFiles.Stamp();
        var draft = EmailsDatabase.Draft() with { Subject = $"State {stamp}" };
        emails.MailService.AnswerNext(Result.Success());
        emails.MailService.AnswerNext(Result.Fail(ServiceBusy));
        emails.MailService.AnswerNext(Result.Fail(Refused));
        var (sent, _, _) = await emails.QueueAndRunAsync(draft);
        var (busy, _, _) = await emails.QueueAndRunAsync(draft with { Key = EmailsDatabase.NewKey() });
        var (refused, _, _) = await emails.QueueAndRunAsync(draft with { Key = EmailsDatabase.NewKey() });
        var queued = (await emails.QueueAsync(draft with { Key = EmailsDatabase.NewKey() })).Value;

        var request = ListRequest.Parse(1, 10, null, $"text:contains:{stamp}").Value;
        var page = (await emails.LogAsync((log, token) => log.ListAsync(request, token))).Value;

        Assert.Equal(
            new Dictionary<EmailMessageId, (EmailState, string?)>
            {
                [sent] = (EmailState.Sent, null),
                [busy] = (EmailState.Waiting, ServiceBusy.Code),
                [refused] = (EmailState.Failed, Refused.Code),
                [queued] = (EmailState.Waiting, null),
            },
            page.Items.ToDictionary(email => email.Id, email => (email.State, email.Problem?.Code)));
    }

    [Fact]
    public async Task SendAgainAsync_EmailThatCouldNotBeSent_IsSentByTheSameRun()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        emails.MailService.AnswerNext(Result.Fail(Refused));
        var (id, run, _) = await emails.QueueAndRunAsync();

        var again = await SendAgainAsync(emails, id);
        var outcome = await emails.RunAsync(run);

        Assert.Equal((EmailState.Waiting, null), (again.Value.State, again.Value.Problem));
        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        Assert.Equal(EmailState.Sent, (await GetAsync(emails, id)).State);
    }

    [Fact]
    public async Task SendAgainAsync_EmailWaitingForItsNextTry_IsTriedAtOnce()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        emails.MailService.AnswerNext(Result.Fail(ServiceBusy));
        var (id, run, _) = await emails.QueueAndRunAsync();

        var again = await SendAgainAsync(emails, id);

        Assert.Null(again.Value.NextTryAt);
        Assert.Equal(JobRunStatus.Succeeded, (await emails.RunAsync(run)).Status);
    }

    [Fact]
    public async Task SendAgainAsync_EmailSentOrOnItsWay_IsRefused()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var (sent, _, _) = await emails.QueueAndRunAsync();
        var queued = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;

        var ofTheSent = await SendAgainAsync(emails, sent);
        var beforeTheHandOver = await SendAgainAsync(emails, queued);
        await emails.HandOverAsync(queued);
        var afterTheHandOver = await SendAgainAsync(emails, queued);

        Assert.All([ofTheSent, beforeTheHandOver, afterTheHandOver], refused => Assert.Equal(EmailErrors.NotResendable, refused.Error));
        Assert.Single(emails.MailService.Given);
    }

    [Fact]
    public async Task SendAgainAsync_EmailsNotSetUp_IsRefusedAndLeavesTheEmailAsItWas()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        await using var notSetUp = await EmailsDatabase.CreateAsync(EmailDelivery.None);
        emails.MailService.AnswerNext(Result.Fail(Refused));
        var (id, _, _) = await emails.QueueAndRunAsync();

        var refused = await SendAgainAsync(notSetUp, id);

        Assert.Equal(EmailErrors.NotSetUp, refused.Error);
        var email = await GetAsync(emails, id);
        Assert.Equal((EmailState.Failed, Refused.Code), (email.State, email.Problem?.Code));
    }

    [Fact]
    public async Task GetAndSendAgainAsync_UnknownEmail_IsNotFound()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var unknown = EmailMessageId.Create();

        Assert.Equal(EmailErrors.NotFound, (await emails.LogAsync((log, token) => log.GetAsync(unknown, token))).Error);
        Assert.Equal(EmailErrors.NotFound, (await SendAgainAsync(emails, unknown)).Error);
    }

    [Theory]
    [InlineData(EmailDelivery.None)]
    [InlineData(EmailDelivery.Folder)]
    [InlineData(EmailDelivery.Microsoft365)]
    public async Task GetDelivery_EachWayToDeliver_SaysWhatAnAdministratorNeedsToKnow(EmailDelivery delivery)
    {
        await using var emails = await EmailsDatabase.CreateAsync(delivery);

        var details = await emails.LogAsync((log, _) => Task.FromResult(log.GetDelivery()));

        Assert.Equal(delivery, details.Delivery);
        Assert.Equal(delivery == EmailDelivery.None ? null : EmailsDatabase.Sender.Address, details.SenderAddress);
        Assert.Equal(delivery == EmailDelivery.None ? null : EmailsDatabase.Sender.Name, details.SenderName);
        Assert.Equal(delivery == EmailDelivery.Folder, details.Folder is not null);
    }

    private static async Task<EmailDetails> GetAsync(EmailsDatabase emails, EmailMessageId id) => (await emails.LogAsync((log, token) => log.GetAsync(id, token))).Value;

    private static Task<Result<EmailDetails>> SendAgainAsync(EmailsDatabase emails, EmailMessageId id) => emails.LogAsync((log, token) => log.SendAgainAsync(id, token));

    private static async Task NameRunAsync(EmailsDatabase emails, EmailMessageId id, JobRunId run) =>
        Assert.Equal(1, await emails.QueryAsync((context, token) => context.Messages.Where(m => m.Id == id).ExecuteUpdateAsync(s => s.SetProperty(m => m.RunId, (JobRunId?)run), token)));

    private static async Task StopAsync(EmailsDatabase emails, JobRunId run)
    {
        await using var scope = emails.Services.CreateAsyncScope();

        Assert.True((await scope.ServiceProvider.GetRequiredService<IJobAdministration>().CancelAsync(run, TestContext.Current.CancellationToken)).IsSuccess);
    }
}
