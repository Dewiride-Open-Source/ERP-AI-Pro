using System.Net;
using System.Text;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Authentication.Graph;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Email.Sending;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Email;
using Dewiride.Erp.Testing.Graph;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.Host.Api.IntegrationTests.Email;

// The whole way of an email in the API host, from the queue through its job to Microsoft Graph, which the test mailbox answers.
public sealed class EmailDeliveryTests(EmailDeliveryTests.Fixture fixture) : IClassFixture<EmailDeliveryTests.Fixture>
{
    [Fact]
    public void Services_Api_HoldOneTransportForEveryDeliveryButNone()
    {
        using var scope = fixture.Factory.Services.CreateScope();

        var deliveries = scope.ServiceProvider.GetServices<IEmailTransport>().Select(transport => transport.Delivery).Order();

        Assert.Equal(Enum.GetValues<EmailDelivery>().Where(delivery => delivery != EmailDelivery.None).Order(), deliveries);
    }

    [Fact]
    public void Services_Api_GiveTheMailClientLongerThanTheOthersAndLessThanTheJobsAttempt()
    {
        var limits = fixture.Factory.Services.GetRequiredService<IOptionsMonitor<HttpStandardResilienceOptions>>().Get($"{MicrosoftGraph.MailHttpClientName}-standard");

        Assert.Equal((GraphEmailTransport.RequestLimit, GraphEmailTransport.RequestLimit), (limits.TotalRequestTimeout.Timeout, limits.AttemptTimeout.Timeout));
        Assert.True(new HttpStandardResilienceOptions().TotalRequestTimeout.Timeout < GraphEmailTransport.RequestLimit);
        Assert.True(GraphEmailTransport.RequestLimit < SendEmailJob.Definition.AttemptTimeout);
    }

    [Fact]
    public async Task SendAsync_QueuedEmail_ReachesMicrosoftGraphOnceAndIsRecordedAsSent()
    {
        var recipient = NewRecipient();
        var id = await QueueAsync(recipient);

        var outcome = await new EmailDriver(fixture.Factory.Services).SendAsync(id, TestContext.Current.CancellationToken);

        Assert.Equal((JobRunStatus.Succeeded, (string?)null), (outcome.Status, outcome.ErrorCode));
        var taken = Assert.Single(fixture.Mailbox.Sent, email => email.Recipients.Contains(recipient));
        Assert.Equal("A sample needs you", taken.Subject);
        Assert.Contains("Please look at it.", taken.Html, StringComparison.Ordinal);
        Assert.Contains($"Sent by {TestMailbox.Name}", taken.Html, StringComparison.Ordinal);
        var logged = await LoggedAsync(id);
        Assert.Equal(EmailState.Sent, logged.State);
        Assert.NotNull(logged.SentAt);
        Assert.Null(logged.Problem);
    }

    [Fact]
    public async Task SendAsync_EmailWithAFile_ReachesMicrosoftGraphWithTheFileAsItWasUploaded()
    {
        var recipient = NewRecipient();
        var terms = Encoding.UTF8.GetBytes("The terms of the sample.");
        var id = await QueueAsync(recipient, await UploadAsync("terms.txt", "text/plain", terms));

        await new EmailDriver(fixture.Factory.Services).SendAsync(id, TestContext.Current.CancellationToken);

        var file = Assert.Single(Assert.Single(fixture.Mailbox.Sent, email => email.Recipients.Contains(recipient)).Attachments);
        Assert.Equal(("terms.txt", "text/plain"), (file.FileName, file.ContentType));
        Assert.Equal(terms, file.Content);
    }

    [Fact]
    public async Task SendAsync_SenderNotYetAllowed_WaitsForItsNextTryWithTheReason()
    {
        var recipient = NewRecipient();
        fixture.Mailbox.Refuse(recipient.Address, HttpStatusCode.Forbidden, TestMailbox.AccessDeniedCode);
        var id = await QueueAsync(recipient);

        var outcome = await new EmailDriver(fixture.Factory.Services).SendAsync(id, TestContext.Current.CancellationToken);

        Assert.Equal((JobRunStatus.Failed, EmailErrors.SenderRefused.Code), (outcome.Status, outcome.ErrorCode));
        var logged = await LoggedAsync(id);
        Assert.Equal(EmailState.Waiting, logged.State);
        Assert.NotNull(logged.NextTryAt);
        Assert.Equal(EmailErrors.SenderRefused.Message, logged.Problem?.Message);
        Assert.DoesNotContain(fixture.Mailbox.Sent, email => email.Recipients.Contains(recipient));
    }

    [Fact]
    public async Task SendAsync_EmailMicrosoftGraphRejects_IsGivenUpAtOnceWithTheReason()
    {
        var recipient = NewRecipient();
        fixture.Mailbox.Refuse(recipient.Address, HttpStatusCode.BadRequest, "ErrorInvalidRecipients");
        var id = await QueueAsync(recipient);

        var outcome = await new EmailDriver(fixture.Factory.Services).SendAsync(id, TestContext.Current.CancellationToken);

        Assert.Equal((JobRunStatus.DeadLettered, EmailErrors.Rejected.Code), (outcome.Status, outcome.ErrorCode));
        var logged = await LoggedAsync(id);
        Assert.Equal((EmailState.Failed, EmailErrors.Rejected.Message), (logged.State, logged.Problem?.Message));
    }

    private static EmailRecipient NewRecipient() => new("Asha Rao", $"asha.{Guid.CreateVersion7():N}@example.com");

    private async Task<AttachmentId> UploadAsync(string fileName, string contentType, byte[] content)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        using var stream = new MemoryStream(content, writable: false);
        var uploaded = await scope.ServiceProvider.GetRequiredService<IAttachmentService>().UploadAsync(new AttachmentUpload(fileName, contentType, stream, Record: null), TestContext.Current.CancellationToken);
        Assert.True(uploaded.IsSuccess);

        return uploaded.Value.Id;
    }

    private async Task<EmailMessageId> QueueAsync(EmailRecipient recipient, params AttachmentId[] attachments)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var content = new EmailContent("Samples", "A sample needs you", [new EmailParagraph("Please look at it.")]);
        var draft = new EmailDraft("test.emails.sample", $"delivery:{Guid.CreateVersion7()}", [recipient], "A sample needs you", content) { Attachments = attachments };
        var queued = await scope.ServiceProvider.GetRequiredService<IEmails>().QueueAsync(draft, TestContext.Current.CancellationToken);
        Assert.True(queued.IsSuccess);

        return queued.Value;
    }

    private async Task<EmailDetails> LoggedAsync(EmailMessageId id)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var logged = await scope.ServiceProvider.GetRequiredService<IEmailLog>().GetAsync(id, TestContext.Current.CancellationToken);
        Assert.True(logged.IsSuccess);

        return logged.Value;
    }

    public sealed class Fixture : IAsyncDisposable
    {
        public ErpApiFactory Factory { get; } = new();

        public TestMailbox Mailbox => Factory.Services.GetRequiredService<TestMailbox>();

        public ValueTask DisposeAsync() => Factory.DisposeAsync();
    }
}
