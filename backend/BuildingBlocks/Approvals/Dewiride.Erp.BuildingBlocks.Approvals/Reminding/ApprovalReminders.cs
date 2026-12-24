using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Inbox;
using Dewiride.Erp.BuildingBlocks.Approvals.Persistence;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Reminding;

// Queues the emails to approvers, one for each person, so nobody reads who else was written to. Both read the steps as they stand
// when they run: a step decided in the meantime sends nothing, nor does one of a kind no release declares, which nobody can decide
// or withdraw. A person whose work email is not an address is logged and passed over, so the others still get theirs.
internal sealed partial class ApprovalReminders(
    ApprovalsDbContext context,
    IApproverContacts contacts,
    ApprovalRecipients recipients,
    ApprovalKindCatalog kinds,
    IEnumerable<IRecordNames> recordNames,
    IEnumerable<IPersonNames> personNames,
    IEmails emails,
    TimeProvider timeProvider,
    ILogger<ApprovalReminders> logger)
{
    public async Task NotifyAsync(ApprovalStepId id, CancellationToken cancellationToken)
    {
        if (!emails.IsSetUp || await WaitingStep.In(context).SingleOrDefaultAsync(waiting => waiting.Id == id, cancellationToken).ConfigureAwait(false) is not { } step || !IsDecidable(step))
        {
            return;
        }

        var found = (await recipients.OfAsync([step], cancellationToken).ConfigureAwait(false))[step.Id];
        if (found.Count == 0)
        {
            LogNobody(step.RequestId.Value, step.Kind);
            return;
        }

        var names = await NamesOfAsync([step], cancellationToken).ConfigureAwait(false);
        foreach (var recipient in found)
        {
            await QueueAsync(recipient.Contact, ApprovalEmailTexts.Notice(step, recipient, kinds, names), cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task RemindAsync(CancellationToken cancellationToken)
    {
        if (!emails.IsSetUp || !await contacts.AreWrittenToAsync(cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        var today = IndianStandardTime.Today(timeProvider);
        var waiting = (await WaitingStep.In(context).ToListAsync(cancellationToken).ConfigureAwait(false)).Where(IsDecidable).ToList();
        var due = waiting.Where(step => step.LastDay <= today).OrderBy(step => step.DueAt).ThenBy(step => step.RequestId.Value).ToList();
        if (due.Count == 0)
        {
            return;
        }

        var found = await recipients.OfAsync(waiting, cancellationToken).ConfigureAwait(false);
        var later = waiting
            .Where(step => step.LastDay > today)
            .SelectMany(step => found[step.Id])
            .CountBy(recipient => recipient.Contact.ObjectId)
            .ToDictionary();
        var names = await NamesOfAsync(due, cancellationToken).ConfigureAwait(false);
        foreach (var person in due.SelectMany(step => found[step.Id].Select(recipient => (Step: step, recipient.Contact))).GroupBy(line => line.Contact.ObjectId))
        {
            var contact = person.First().Contact;
            var draft = ApprovalEmailTexts.Reminder(today, contact, [.. person.Select(line => line.Step)], later.GetValueOrDefault(person.Key), kinds, names);
            await QueueAsync(contact, draft, cancellationToken).ConfigureAwait(false);
        }
    }

    private bool IsDecidable(WaitingStep step) => kinds.Find(step.Kind) is not null;

    private Task<ApprovalNames> NamesOfAsync(IReadOnlyCollection<WaitingStep> steps, CancellationToken cancellationToken) =>
        ApprovalNames.ResolveAsync(
            [.. steps.Select(step => (step.SubjectType, step.SubjectId))],
            [.. steps.Select(step => step.RequestedFor), .. steps.Select(step => step.SubmittedBy), .. steps.Select(step => step.ApproverId).OfType<Guid>()],
            recordNames,
            personNames,
            cancellationToken);

    private async Task QueueAsync(ApproverContact contact, EmailDraft draft, CancellationToken cancellationToken)
    {
        var queued = await emails.QueueAsync(draft, cancellationToken).ConfigureAwait(false);
        if (queued.Error is { } error)
        {
            LogNotQueued(draft.Kind, contact.ObjectId, error.Code);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Approval request {RequestId} of {Kind} waits for nobody the ERP can write to")]
    private partial void LogNobody(Guid requestId, string kind);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The {Kind} email to {Person} was not queued: {Code}")]
    private partial void LogNotQueued(string kind, Guid person, string code);
}
