using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Email.Sending;
using Dewiride.Erp.BuildingBlocks.Email.Template;
using Dewiride.Erp.BuildingBlocks.Kernel.Contact;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Email.Queueing;

// An email found already queued is announced like a new one, because whoever queued it may have stopped, or lost the answer to its
// commit, before announcing it.
internal sealed class EmailQueue(
    EmailDbContext emails,
    EmailTemplate template,
    EmailRelay relay,
    IAttachmentService attachments,
    UnitOfWorkSignal signal,
    IOptions<EmailOptions> options,
    TimeProvider timeProvider) : IEmails
{
    private const int UniqueIndexViolation = 2601;

    private const int UniqueConstraintViolation = 2627;

    public bool IsSetUp => options.Value.Delivery != EmailDelivery.None;

    public async Task<Result<EmailMessageId>> QueueAsync(ModuleDbContext context, EmailDraft draft, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(draft);

        draft.EnsureWellFormed();
        if (context.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException($"A {draft.Kind} email was queued on {context.GetType().Name} outside a unit of work; queue it in the command that makes the change, so it commits with the change.");
        }

        if (context.Model.FindEntityType(typeof(EmailMessage)) is null)
        {
            throw new InvalidOperationException($"{context.GetType().Name} maps no emails; declare `public DbSet<EmailMessage> EmailMessages => Set<EmailMessage>();`.");
        }

        if (!IsSetUp)
        {
            return EmailErrors.NotSetUp;
        }

        // A query never returns a row not yet saved, so an email the same unit of work queued before is found among its tracked rows.
        var messages = context.Set<EmailMessage>();
        var queued = messages.Local.FirstOrDefault(m => string.Equals(m.Kind, draft.Kind, StringComparison.Ordinal) && EmailKeys.Comparer.Equals(m.Key, draft.Key))?.Id
            ?? await FindAsync(messages, draft, cancellationToken).ConfigureAwait(false);
        if (queued is { } earlier)
        {
            signal.AfterCommit(relay.Announce);

            return earlier;
        }

        var written = await WriteAsync(draft, cancellationToken).ConfigureAwait(false);
        if (written.IsFailure)
        {
            return written.Error!;
        }

        messages.Add(written.Value);
        signal.AfterCommit(relay.Announce);

        return written.Value.Id;
    }

    public async Task<Result<EmailMessageId>> QueueAsync(EmailDraft draft, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(draft);

        draft.EnsureWellFormed();
        if (!IsSetUp)
        {
            return EmailErrors.NotSetUp;
        }

        if (await FindAsync(emails.Messages, draft, cancellationToken).ConfigureAwait(false) is { } earlier)
        {
            relay.Announce();

            return earlier;
        }

        var written = await WriteAsync(draft, cancellationToken).ConfigureAwait(false);
        if (written.IsFailure)
        {
            return written.Error!;
        }

        emails.Messages.Add(written.Value);
        try
        {
            await emails.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            if (await FindAsync(emails.Messages, draft, cancellationToken).ConfigureAwait(false) is { } other)
            {
                relay.Announce();

                return other;
            }

            throw;
        }
        finally
        {
            emails.Entry(written.Value).State = EntityState.Detached;
        }

        relay.Announce();

        return written.Value.Id;
    }

    private static async Task<EmailMessageId?> FindAsync(DbSet<EmailMessage> messages, EmailDraft draft, CancellationToken cancellationToken) =>
        await messages
            .Where(m => m.Kind == draft.Kind && m.Key == draft.Key)
            .Select(m => (EmailMessageId?)m.Id)
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);

    private async Task<Result<EmailMessage>> WriteAsync(EmailDraft draft, CancellationToken cancellationToken)
    {
        if (draft.Recipients.Any(recipient => !EmailAddresses.IsWellFormed(recipient.Address)))
        {
            return EmailErrors.RecipientInvalid;
        }

        var attachable = await EnsureAttachableAsync(draft.Attachments, cancellationToken).ConfigureAwait(false);
        if (attachable.IsFailure)
        {
            return attachable.Error!;
        }

        var subject = EmailSubjects.Normalise(draft.Subject);

        return new EmailMessage(
            EmailMessageId.Create(),
            draft.Kind,
            draft.Key,
            draft.Recipients,
            subject,
            template.Render(subject, draft.Content),
            draft.Attachments,
            timeProvider.GetUtcNow());
    }

    private async Task<Result> EnsureAttachableAsync(IReadOnlyList<AttachmentId> ids, CancellationToken cancellationToken)
    {
        long total = 0;
        foreach (var id in ids)
        {
            var file = await attachments.GetAsync(id, cancellationToken).ConfigureAwait(false);
            if (file.IsFailure)
            {
                return EmailErrors.AttachmentMissing;
            }

            total += file.Value.SizeBytes;
        }

        return total > EmailDraft.MaxAttachmentBytes ? EmailErrors.AttachmentsTooLarge : Result.Success();
    }
}
