using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Sending;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Attachments;
using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.BuildingBlocks.Jobs.Queue;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Email;

[Collection(EmailHolders.Name)]
public sealed class SendingTests
{
    private static readonly Error ServiceBusy = Error.Unavailable("email.service-unavailable", "The mail service cannot take emails now.");

    private static readonly Error Refused = Error.Failure("email.refused", "The mail service refused this email.");

    [Fact]
    public async Task RunAsync_QueuedEmail_IsSentAndKeepsNothingOfItsText()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var draft = EmailsDatabase.Draft();
        var id = (await emails.QueueAsync(draft)).Value;
        var html = (await emails.EmailAsync(id)).Html;
        var run = await emails.HandOverAsync(id);
        emails.Clock.Advance(TimeSpan.FromMinutes(3));

        var outcome = await emails.RunAsync(run);

        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        var sent = Assert.Single(emails.MailService.Given);
        Assert.Equal((id, EmailsDatabase.Sender, draft.Subject, html), (sent.Id, sent.Sender, sent.Subject, sent.Html));
        Assert.Equal([EmailsDatabase.Asha], sent.Recipients);
        Assert.Empty(sent.Attachments);
        var kept = await emails.EmailAsync(id);
        Assert.Equal(emails.Clock.GetUtcNow(), kept.SentAt);
        Assert.Null(kept.Html);
    }

    [Fact]
    public async Task RunAsync_AnotherRunOfASentEmail_SendsNothing()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var (id, _, _) = await emails.QueueAndRunAsync();

        var outcome = await emails.RunAsync(await EnqueueAsync(emails, id));

        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        Assert.Single(emails.MailService.Given);
    }

    [Fact]
    public async Task RunAsync_EmailNoLongerKept_SendsNothing()
    {
        await using var emails = await EmailsDatabase.CreateAsync();

        var outcome = await emails.RunAsync(await EnqueueAsync(emails, EmailMessageId.Create()));

        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        Assert.Empty(emails.MailService.Given);
    }

    [Fact]
    public async Task RunAsync_MailServiceBusy_TriesAgainLaterAndSendsTheEmailOnce()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        emails.MailService.AnswerNext(Result.Fail(ServiceBusy));

        var (id, run, first) = await emails.QueueAndRunAsync();
        var waiting = await emails.EmailAsync(id);
        emails.Clock.Advance(SendEmailJob.Definition.Retry.FirstDelay);
        var second = await emails.RunAsync(run);

        Assert.Equal((JobRunStatus.Failed, ServiceBusy.Code), (first.Status, first.ErrorCode));
        Assert.Null(waiting.SentAt);
        Assert.NotNull(waiting.Html);
        Assert.Equal(JobRunStatus.Succeeded, second.Status);
        Assert.NotNull((await emails.EmailAsync(id)).SentAt);
    }

    [Fact]
    public async Task RunAsync_MailServiceRefusesTheEmail_GivesUpAtOnce()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        emails.MailService.AnswerNext(Result.Fail(Refused));

        var (id, _, outcome) = await emails.QueueAndRunAsync();

        Assert.Equal((JobRunStatus.DeadLettered, Refused.Code), (outcome.Status, outcome.ErrorCode));
        Assert.Null((await emails.EmailAsync(id)).SentAt);
    }

    [Fact]
    public async Task RunAsync_Attachments_GoWithTheEmailInTheirOrder()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var (pdf, text) = (TestFiles.Pdf(150_000), TestFiles.Text("terms", 500));
        var invoice = await emails.UploadAsync("चालान ₹ 7.pdf", TestFiles.PdfType, pdf);
        var terms = await emails.UploadAsync("terms.txt", TestFiles.TextType, text);

        var (_, _, outcome) = await emails.QueueAndRunAsync(EmailsDatabase.Draft() with { Attachments = [invoice, terms] });

        Assert.Equal(JobRunStatus.Succeeded, outcome.Status);
        var sent = Assert.Single(emails.MailService.Given);
        Assert.Equal([("चालान ₹ 7.pdf", TestFiles.PdfType), ("terms.txt", TestFiles.TextType)], sent.Attachments.Select(file => (file.FileName, file.ContentType)));
        Assert.Equal(pdf, sent.Attachments[0].Content.ToArray());
        Assert.Equal(text, sent.Attachments[1].Content.ToArray());
    }

    [Fact]
    public async Task RunAsync_AttachmentDeletedSinceTheEmailWasQueued_GivesUpWithoutSendingTheRest()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var file = await emails.UploadAsync("invoice.pdf", TestFiles.PdfType, TestFiles.Pdf(64));
        var id = (await emails.QueueAsync(EmailsDatabase.Draft() with { Attachments = [file] })).Value;
        await emails.DeleteFileAsync(file);

        var outcome = await emails.RunAsync(await emails.HandOverAsync(id));

        Assert.Equal((JobRunStatus.DeadLettered, EmailErrors.AttachmentMissing.Code), (outcome.Status, outcome.ErrorCode));
        Assert.Empty(emails.MailService.Given);
    }

    [Fact]
    public async Task RunAsync_EmailsSwitchedOffSinceTheEmailWasQueued_GivesUpSayingSo()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        await using var switchedOff = await EmailsDatabase.CreateAsync(EmailDelivery.None);
        var id = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;

        var outcome = await switchedOff.RunAsync(await emails.HandOverAsync(id));

        Assert.Equal((JobRunStatus.DeadLettered, EmailErrors.NotSetUp.Code), (outcome.Status, outcome.ErrorCode));
        Assert.Null((await emails.EmailAsync(id)).SentAt);
    }

    [Fact]
    public async Task RunAsync_StoppedRightAfterTheMailServiceTookTheEmail_StillRecordsThatItWasSent()
    {
        await using var emails = await EmailsDatabase.CreateAsync();
        var id = (await emails.QueueAsync(EmailsDatabase.Draft())).Value;
        using var stopping = new CancellationTokenSource();
        emails.MailService.AnswerNext(() =>
        {
            stopping.Cancel();

            return Result.Success();
        });
        await using var scope = emails.Services.CreateAsyncScope();
        var job = ActivatorUtilities.CreateInstance<SendEmailJob>(scope.ServiceProvider);

        var result = await job.RunAsync(new EmailToSend(id.Value), new JobContext(JobRunId.Create(), 1), stopping.Token);

        Assert.True(result.IsSuccess);
        Assert.NotNull((await emails.EmailAsync(id)).SentAt);
    }

    private static async Task<JobRunId> EnqueueAsync(EmailsDatabase emails, EmailMessageId id)
    {
        await using var scope = emails.Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IJobQueue>().EnqueueAsync<SendEmailJob, EmailToSend>(new EmailToSend(id.Value), EmailsDatabase.NewKey(), TestContext.Current.CancellationToken);
    }
}
