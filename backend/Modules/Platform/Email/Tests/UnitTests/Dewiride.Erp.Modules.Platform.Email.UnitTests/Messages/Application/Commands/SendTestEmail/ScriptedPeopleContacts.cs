using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;

namespace Dewiride.Erp.Modules.Platform.Email.UnitTests.Messages.Application.Commands.SendTestEmail;

internal sealed class ScriptedPeopleContacts(params PersonContact[] people) : IPeopleContacts
{
    public Task<IReadOnlyList<PersonContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PersonContact>>([.. people.Where(person => objectIds.Contains(person.ObjectId))]);

    public Task<IReadOnlyList<PersonContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken) =>
        throw new NotSupportedException("A test email goes to the caller alone.");
}
