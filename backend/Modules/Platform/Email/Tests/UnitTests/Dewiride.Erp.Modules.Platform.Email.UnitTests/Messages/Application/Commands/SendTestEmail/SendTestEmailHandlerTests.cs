using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Dewiride.Erp.Modules.Platform.Email.Messages.Application.Commands.SendTestEmail;

namespace Dewiride.Erp.Modules.Platform.Email.UnitTests.Messages.Application.Commands.SendTestEmail;

public sealed class SendTestEmailHandlerTests
{
    private static readonly PersonContact Caller = new(new Guid("019b0000-0000-7000-8000-000000000001"), "Asha Rao", "asha@example.com");

    private static readonly PersonContact Colleague = new(new Guid("019b0000-0000-7000-8000-000000000002"), "Ravi Kumar", "ravi@example.com");

    [Fact]
    public async Task HandleAsync_CallerWithARecord_QueuesATestToTheirWorkEmailAlone()
    {
        var waiting = EmailSamples.Email(EmailState.Waiting);
        var emails = new RecordingEmails { Queued = waiting.Id };
        var log = new RecordingEmailLog { Email = waiting };

        var result = await Handler(emails, log).HandleAsync(new SendTestEmailCommand(), TestContext.Current.CancellationToken);

        Assert.Same(waiting, result.Value);
        Assert.Equal(waiting.Id, log.ReceivedId);
        var draft = Assert.Single(emails.Drafts);
        Assert.Equal(SendTestEmailHandler.Kind, draft.Kind);
        Assert.Equal([new EmailRecipient("Asha Rao", "asha@example.com")], draft.Recipients);
        Assert.Equal("Test email from Example ERP", draft.Subject);
        Assert.Equal(("Emails", "This is a test email"), (draft.Content.Area, draft.Content.Heading));
        Assert.Equal([new EmailParagraph("Emails from the ERP reach you.")], draft.Content.Blocks);
        Assert.Empty(draft.Attachments);
    }

    [Fact]
    public async Task HandleAsync_AskedTwice_QueuesTwoEmails()
    {
        var emails = new RecordingEmails();
        var handler = Handler(emails, new RecordingEmailLog());

        await handler.HandleAsync(new SendTestEmailCommand(), TestContext.Current.CancellationToken);
        await handler.HandleAsync(new SendTestEmailCommand(), TestContext.Current.CancellationToken);

        Assert.Equal(2, emails.Drafts.Select(draft => draft.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public async Task HandleAsync_ErpNotSetUpToSendEmails_SaysSoAndQueuesNothing()
    {
        var emails = new RecordingEmails { IsSetUp = false };
        var log = new RecordingEmailLog { Delivery = new EmailDeliveryDetails(EmailDelivery.None, null, null) };

        var result = await Handler(emails, log).HandleAsync(new SendTestEmailCommand(), TestContext.Current.CancellationToken);

        Assert.Equal(EmailErrors.NotSetUp, result.Error);
        Assert.Empty(emails.Drafts);
    }

    [Fact]
    public async Task HandleAsync_CallerWithoutARecord_IsRefusedAndQueuesNothing()
    {
        var emails = new RecordingEmails();

        var result = await new SendTestEmailHandler(emails, new RecordingEmailLog(), new ScriptedPeopleContacts(Colleague), new Actor(Caller.ObjectId))
            .HandleAsync(new SendTestEmailCommand(), TestContext.Current.CancellationToken);

        Assert.Equal(EmailErrors.RecipientInvalid, result.Error);
        Assert.Empty(emails.Drafts);
    }

    [Fact]
    public async Task HandleAsync_EmailTheQueueRefuses_ReturnsTheRefusal()
    {
        var emails = new RecordingEmails { Queued = EmailErrors.RecipientInvalid };
        var log = new RecordingEmailLog();

        var result = await Handler(emails, log).HandleAsync(new SendTestEmailCommand(), TestContext.Current.CancellationToken);

        Assert.Equal(EmailErrors.RecipientInvalid, result.Error);
        Assert.Empty(log.Calls);
    }

    private static SendTestEmailHandler Handler(RecordingEmails emails, RecordingEmailLog log) =>
        new(emails, log, new ScriptedPeopleContacts(Colleague, Caller), new Actor(Caller.ObjectId));

    private sealed record Actor(Guid ActorId) : IActorContext
    {
        public bool IsAuthenticated => true;
    }
}
