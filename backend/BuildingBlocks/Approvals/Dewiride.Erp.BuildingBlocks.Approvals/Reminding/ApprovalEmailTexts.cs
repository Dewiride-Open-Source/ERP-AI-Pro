using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Approvals.Definitions;
using Dewiride.Erp.BuildingBlocks.Approvals.Inbox;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Queueing;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Reminding;

// What the two emails say, in the words of the Approvals pages their links open. Each email goes to one person, so its key names
// the occasion and that person: a step's notice reaches a person once, and the morning's reminder once a day.
internal static class ApprovalEmailTexts
{
    public const string StepWaitingKind = "platform.approvals.step-waiting";

    public const string DailyReminderKind = "platform.approvals.daily-reminder";

    public const int MaxListed = 20;

    private const string Area = "Approvals";

    private const string ApprovalsPage = "/platform/approvals";

    public static EmailDraft Notice(WaitingStep step, ApprovalRecipient recipient, ApprovalKindCatalog kinds, ApprovalNames names)
    {
        ArgumentNullException.ThrowIfNull(step);
        ArgumentNullException.ThrowIfNull(recipient);
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(names);

        var title = kinds.TitleOf(step.Kind);
        var record = names.RecordName(step.SubjectType, step.SubjectId);
        var facts = new List<EmailFact> { new("Kind of request", title) };
        if (record is not null)
        {
            facts.Add(new EmailFact("Record", record));
        }

        facts.Add(new EmailFact("Asked by", names.PersonName(step.RequestedFor) ?? "An unknown person"));
        if (step.SubmittedBy != step.RequestedFor)
        {
            facts.Add(new EmailFact("Submitted by", step.SubmittedBy == ActorIds.System ? "The ERP" : names.PersonName(step.SubmittedBy) ?? "An unknown person"));
        }

        facts.Add(new EmailFact("Step", step.Title));
        facts.Add(new EmailFact("Due", $"By the end of {LongDate(step.LastDay)}"));

        return new EmailDraft(
            StepWaitingKind,
            $"{step.Id.Value:D}:{recipient.Contact.ObjectId:D}",
            [new EmailRecipient(recipient.Contact.DisplayName, recipient.Contact.WorkEmail)],
            record is null ? $"Approval needed: {title}" : $"Approval needed: {title} ({record})",
            new EmailContent(
                Area,
                "A request is waiting for your approval",
                [new EmailFacts(facts), new EmailButton("Open the request", PageOf(step)), new EmailNote(ReasonOf(step, recipient.Reason, names))]));
    }

    public static EmailDraft Reminder(DateOnly today, ApproverContact person, IReadOnlyList<WaitingStep> due, int dueLater, ApprovalKindCatalog kinds, ApprovalNames names)
    {
        ArgumentNullException.ThrowIfNull(person);
        ArgumentNullException.ThrowIfNull(due);
        ArgumentOutOfRangeException.ThrowIfZero(due.Count, nameof(due));
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(names);

        var subject = due.Count == 1 ? "1 request needs your decision today" : $"{Count(due.Count)} requests need your decision today";
        var blocks = new List<EmailBlock> { new EmailList([.. due.Take(MaxListed).Select(step => LineOf(step, today, kinds, names))]) };
        if (due.Count > MaxListed)
        {
            var unlisted = due.Count - MaxListed;
            blocks.Add(new EmailParagraph(unlisted == 1 ? "1 more is due today or late." : $"{Count(unlisted)} more are due today or late."));
        }

        if (dueLater > 0)
        {
            blocks.Add(new EmailParagraph(dueLater == 1 ? "1 more request waits for you and is not due yet." : $"{Count(dueLater)} more requests wait for you and are not due yet."));
        }

        blocks.Add(new EmailButton("Open Approvals", ApprovalsPage));
        blocks.Add(new EmailNote("You get this email on a working morning when a request that waits for you is due that day or late."));

        return new EmailDraft(
            DailyReminderKind,
            string.Create(CultureInfo.InvariantCulture, $"{today:yyyy-MM-dd}:{person.ObjectId:D}"),
            [new EmailRecipient(person.DisplayName, person.WorkEmail)],
            subject,
            new EmailContent(Area, subject, blocks));
    }

    private static EmailListItem LineOf(WaitingStep step, DateOnly today, ApprovalKindCatalog kinds, ApprovalNames names)
    {
        var title = kinds.TitleOf(step.Kind);
        var record = names.RecordName(step.SubjectType, step.SubjectId);
        var asker = names.PersonName(step.RequestedFor) ?? "an unknown person";
        var due = step.LastDay < today ? $"Was due by the end of {LongDate(step.LastDay)}." : "Due by the end of today.";

        return new EmailListItem(record is null ? title : $"{title}: {record}", $"Asked by {asker}. {due}", PageOf(step));
    }

    private static string ReasonOf(WaitingStep step, RecipientReason reason, ApprovalNames names) => reason switch
    {
        RecipientReason.Approver => "You get this email because this step waits for you.",
        RecipientReason.RoleHolder => $"This step waits for {ApproverOf(step, names)}. Everyone it waits for gets this email, and the first of them to decide settles it.",
        _ => $"This step waits for {ApproverOf(step, names)}, but the ERP cannot reach them by email. Every administrator gets this email instead, because an administrator can decide it in their place.",
    };

    private static string ApproverOf(WaitingStep step, ApprovalNames names) => step.ApproverRole switch
    {
        ErpRole.Finance => "Finance",
        ErpRole.Hr => "HR",
        ErpRole.Manager => "the managers",
        ErpRole.Administrator => "the administrators",
        _ => names.PersonName(step.ApproverId) ?? "an unknown person",
    };

    private static string PageOf(WaitingStep step) => $"{ApprovalsPage}/requests/{step.RequestId.Value:D}";

    private static string LongDate(DateOnly date) => date.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture);

    private static string Count(int count) => count.ToString(CultureInfo.InvariantCulture);
}
