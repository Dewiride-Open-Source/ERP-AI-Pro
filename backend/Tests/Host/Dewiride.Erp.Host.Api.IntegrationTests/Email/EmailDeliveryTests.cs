using System.Net;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Email;
using Dewiride.Erp.Testing.Graph;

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

    private async Task<EmailMessageId> QueueAsync(EmailRecipient recipient)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var draft = new EmailDraft("test.emails.sample", $"delivery:{Guid.CreateVersion7()}", [recipient], "A sample needs you", new EmailContent("A sample needs you", [new EmailParagraph("Please look at it.")]));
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
