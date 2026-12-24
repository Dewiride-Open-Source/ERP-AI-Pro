using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Microsoft.FeatureManagement;

namespace Dewiride.Erp.Modules.Platform.Approvals.Integration;

// An email's links open this module's pages, so nobody is written to while the module's flag is off.
internal sealed class UsersApproverContacts(IPeopleContacts people, IVariantFeatureManagerSnapshot features) : IApproverContacts
{
    public async Task<IReadOnlyList<ApproverContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken) =>
        await IsOnAsync(cancellationToken).ConfigureAwait(false)
            ? ToApprovers(await people.ContactsOfAsync(objectIds, cancellationToken).ConfigureAwait(false))
            : [];

    public async Task<IReadOnlyList<ApproverContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken) =>
        await IsOnAsync(cancellationToken).ConfigureAwait(false)
            ? ToApprovers(await people.HoldersOfAsync(role, cancellationToken).ConfigureAwait(false))
            : [];

    private static IReadOnlyList<ApproverContact> ToApprovers(IReadOnlyList<PersonContact> contacts) =>
        [.. contacts.Select(contact => new ApproverContact(contact.ObjectId, contact.DisplayName, contact.WorkEmail))];

    private ValueTask<bool> IsOnAsync(CancellationToken cancellationToken) => features.IsEnabledAsync(ApprovalsModule.FeatureFlag, cancellationToken);
}
