using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence;

namespace Dewiride.Erp.BuildingBlocks.Email.Queueing;

// An email is queued, never sent, by the code that asks for it: a job of its own sends it after the commit and tries again while
// the mail service cannot take it. A command queues it on its module's context, last in its unit of work, so the email is saved
// with the change or not at all; a caller that saves no change of its own, such as a job, queues it without one. One kind and key
// is one email, so asking again for the same occasion answers the email already queued. An email is sent at least once: a process
// that stops between the mail service's answer and its record sends the same email again.
public interface IEmails
{
    bool IsSetUp { get; }

    Task<Result<EmailMessageId>> QueueAsync(ModuleDbContext context, EmailDraft draft, CancellationToken cancellationToken);

    Task<Result<EmailMessageId>> QueueAsync(EmailDraft draft, CancellationToken cancellationToken);
}
