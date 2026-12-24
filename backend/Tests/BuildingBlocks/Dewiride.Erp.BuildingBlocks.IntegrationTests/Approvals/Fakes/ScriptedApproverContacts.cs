using System.Collections.Concurrent;
using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Approvals.Fakes;

// The people the test says the ERP can write to, each with the roles they hold; nobody else has a contact. Approvers are written to
// until the test says otherwise.
internal sealed class ScriptedApproverContacts : IApproverContacts
{
    private readonly ConcurrentDictionary<Guid, (ApproverContact Contact, ErpRole[] Roles)> _people = new();

    public bool AreWrittenTo { get; set; } = true;

    public ApproverContact Add(string name, string workEmail, params ErpRole[] roles)
    {
        var contact = new ApproverContact(Guid.CreateVersion7(), name, workEmail);
        _people[contact.ObjectId] = (contact, roles);

        return contact;
    }

    public Task<bool> AreWrittenToAsync(CancellationToken cancellationToken) => Task.FromResult(AreWrittenTo);

    public Task<IReadOnlyList<ApproverContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ApproverContact>>([.. objectIds.Where(_people.ContainsKey).Select(person => _people[person].Contact)]);

    public Task<IReadOnlyList<ApproverContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<ApproverContact>>([.. _people.Values.Where(person => person.Roles.Contains(role)).Select(person => person.Contact)]);
}
