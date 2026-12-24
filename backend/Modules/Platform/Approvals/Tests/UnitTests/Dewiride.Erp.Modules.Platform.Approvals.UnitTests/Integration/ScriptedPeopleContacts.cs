using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;

namespace Dewiride.Erp.Modules.Platform.Approvals.UnitTests.Integration;

internal sealed class ScriptedPeopleContacts(params PersonContact[] contacts) : IPeopleContacts
{
    public List<IReadOnlyCollection<Guid>> PeopleAsked { get; } = [];

    public List<ErpRole> RolesAsked { get; } = [];

    public Task<IReadOnlyList<PersonContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken)
    {
        PeopleAsked.Add(objectIds);

        return Task.FromResult<IReadOnlyList<PersonContact>>(contacts);
    }

    public Task<IReadOnlyList<PersonContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken)
    {
        RolesAsked.Add(role);

        return Task.FromResult<IReadOnlyList<PersonContact>>(contacts);
    }
}
