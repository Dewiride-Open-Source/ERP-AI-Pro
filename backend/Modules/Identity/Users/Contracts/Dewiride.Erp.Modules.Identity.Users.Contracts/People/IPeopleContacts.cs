using Dewiride.Erp.BuildingBlocks.Kernel.Access;

namespace Dewiride.Erp.Modules.Identity.Users.Contracts.People;

// The people the ERP can write to, each known by the object id of the Entra account their record is linked to. A record that
// is deactivated, deleted or not linked to an account yet is left out, so the answer can name fewer people than were asked
// for, and it comes in no particular order. The ERP assigns Finance, HR and Manager itself; Administrator is what each
// person's last sign-in held, so giving or taking it in Entra counts here from their next sign-in, and Employee, which the
// ERP keeps nowhere, cannot be asked for.
public interface IPeopleContacts
{
    Task<IReadOnlyList<PersonContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken);

    Task<IReadOnlyList<PersonContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken);
}
