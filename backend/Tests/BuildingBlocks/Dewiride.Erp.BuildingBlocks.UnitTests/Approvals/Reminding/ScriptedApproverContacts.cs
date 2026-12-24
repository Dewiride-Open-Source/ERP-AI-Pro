using Dewiride.Erp.BuildingBlocks.Approvals.Reminding;
using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Approvals.Reminding;

// Answers the people the test says the ERP can write to, in the order it added them, and keeps every question it was asked.
internal sealed class ScriptedApproverContacts : IApproverContacts
{
    private readonly List<(ApproverContact Contact, ErpRole[] Roles)> _people = [];

    public List<IReadOnlyCollection<Guid>> PeopleAsked { get; } = [];

    public List<ErpRole> RolesAsked { get; } = [];

    public ApproverContact Add(string name, params ErpRole[] roles)
    {
        var contact = new ApproverContact(Guid.CreateVersion7(), name, $"{name.Split(' ')[0]}@example.com");
        _people.Add((contact, roles));

        return contact;
    }

    public Task<bool> AreWrittenToAsync(CancellationToken cancellationToken) => Task.FromResult(true);

    public Task<IReadOnlyList<ApproverContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken)
    {
        PeopleAsked.Add(objectIds);

        return Task.FromResult<IReadOnlyList<ApproverContact>>([.. _people.Select(person => person.Contact).Where(contact => objectIds.Contains(contact.ObjectId))]);
    }

    public Task<IReadOnlyList<ApproverContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken)
    {
        RolesAsked.Add(role);

        return Task.FromResult<IReadOnlyList<ApproverContact>>([.. _people.Where(person => person.Roles.Contains(role)).Select(person => person.Contact)]);
    }
}
