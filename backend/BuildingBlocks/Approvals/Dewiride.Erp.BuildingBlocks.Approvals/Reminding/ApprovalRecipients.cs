using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.BuildingBlocks.Approvals.Reminding;

// Whom to write to about each waiting step: the person it waits for, or every holder of its role. Nobody is written to about a
// request they asked for or submitted, because nobody decides their own. When that leaves nobody, the step goes to the
// administrators, who may decide any request in its approver's place. The people and the holders of a role are asked for once,
// however many steps wait for them.
internal sealed class ApprovalRecipients(IApproverContacts contacts)
{
    public async Task<IReadOnlyDictionary<ApprovalStepId, IReadOnlyList<ApprovalRecipient>>> OfAsync(IReadOnlyCollection<WaitingStep> steps, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(steps);

        var approvers = steps.Select(step => step.ApproverId).OfType<Guid>().Distinct().ToList();
        var people = approvers.Count == 0
            ? []
            : (await contacts.ContactsOfAsync(approvers, cancellationToken).ConfigureAwait(false)).ToDictionary(contact => contact.ObjectId);
        var holders = new Dictionary<ErpRole, IReadOnlyList<ApproverContact>>();
        var recipients = new Dictionary<ApprovalStepId, IReadOnlyList<ApprovalRecipient>>(steps.Count);
        foreach (var step in steps)
        {
            var found = step switch
            {
                { ApproverId: { } approver } => To(step, people.TryGetValue(approver, out var contact) ? [contact] : [], RecipientReason.Approver),
                { ApproverRole: { } role } => To(step, await HoldersOfAsync(role).ConfigureAwait(false), RecipientReason.RoleHolder),
                _ => [],
            };
            recipients[step.Id] = found.Count > 0
                ? found
                : To(step, await HoldersOfAsync(ErpRole.Administrator).ConfigureAwait(false), RecipientReason.InPlaceOfApprover);
        }

        return recipients;

        async Task<IReadOnlyList<ApproverContact>> HoldersOfAsync(ErpRole role)
        {
            if (!holders.TryGetValue(role, out var known))
            {
                known = await contacts.HoldersOfAsync(role, cancellationToken).ConfigureAwait(false);
                holders[role] = known;
            }

            return known;
        }
    }

    private static IReadOnlyList<ApprovalRecipient> To(WaitingStep step, IReadOnlyList<ApproverContact> found, RecipientReason reason) =>
        [.. found.Where(contact => !step.IsOwnOf(contact.ObjectId)).Select(contact => new ApprovalRecipient(contact, reason))];
}
