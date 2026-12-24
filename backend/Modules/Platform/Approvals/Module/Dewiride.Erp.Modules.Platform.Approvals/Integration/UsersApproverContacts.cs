using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Microsoft.FeatureManagement;

namespace Dewiride.Erp.Modules.Platform.Approvals.Integration;

// An email's links open this module's pages, so approvers are written to only while the module's flag is on.
internal sealed class UsersApproverContacts(IPeopleContacts people, IVariantFeatureManagerSnapshot features) : IApproverContacts
{
    public async Task<bool> AreWrittenToAsync(CancellationToken cancellationToken) =>
        await features.IsEnabledAsync(ApprovalsModule.FeatureFlag, cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<ApproverContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken) =>
        ToApprovers(await people.ContactsOfAsync(objectIds, cancellationToken).ConfigureAwait(false));

    public async Task<IReadOnlyList<ApproverContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken) =>
        ToApprovers(await people.HoldersOfAsync(role, cancellationToken).ConfigureAwait(false));

    private static IReadOnlyList<ApproverContact> ToApprovers(IReadOnlyList<PersonContact> contacts) =>
        [.. contacts.Select(contact => new ApproverContact(contact.ObjectId, contact.DisplayName, contact.WorkEmail))];
}
