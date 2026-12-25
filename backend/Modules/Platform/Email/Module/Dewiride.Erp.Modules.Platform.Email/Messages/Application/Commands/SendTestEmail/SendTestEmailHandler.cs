using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Application.Commands.SendTestEmail;

// The test goes to the work email of the caller's own record, where every other email of the ERP reaches them, and through the
// same queue and job, so it proves all of the way an email takes.
internal sealed class SendTestEmailHandler(IEmails emails, IEmailLog log, IPeopleContacts people, IActorContext actor) : ICommandHandler<SendTestEmailCommand, EmailDetails>
{
    public const string Kind = "platform.email.test";

    public async Task<Result<EmailDetails>> HandleAsync(SendTestEmailCommand command, CancellationToken cancellationToken)
    {
        if (!emails.IsSetUp)
        {
            return EmailErrors.NotSetUp;
        }

        var caller = (await people.ContactsOfAsync([actor.ActorId], cancellationToken).ConfigureAwait(false)).SingleOrDefault();
        if (caller is null)
        {
            return EmailErrors.RecipientInvalid;
        }

        var draft = new EmailDraft(
            Kind,
            Guid.CreateVersion7().ToString(),
            [new EmailRecipient(caller.DisplayName, caller.WorkEmail)],
            $"Test email from {log.GetDelivery().SenderName}",
            new EmailContent("Emails", "This is a test email", [new EmailParagraph("Emails from the ERP reach you.")]));
        var queued = await emails.QueueAsync(draft, cancellationToken).ConfigureAwait(false);

        return queued.IsSuccess ? await log.GetAsync(queued.Value, cancellationToken).ConfigureAwait(false) : queued.Error!;
    }
}
