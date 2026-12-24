using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Dewiride.Erp.Modules.Identity.Users.People.Domain;
using Dewiride.Erp.Modules.Identity.Users.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Identity.Users.PublicApi;

// The Roles column holds the roles' names, and EF Core sends the role of a Contains over it as a number, which matches
// nobody, so the query compares each role a person holds.
internal sealed class PeopleContactDirectory(UsersDbContext context) : IPeopleContacts
{
    public Task<IReadOnlyList<PersonContact>> ContactsOfAsync(IReadOnlyCollection<Guid> objectIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(objectIds);

        return objectIds.Count == 0
            ? Task.FromResult<IReadOnlyList<PersonContact>>([])
            : ReadAsync(context.Users.Where(u => objectIds.Contains(u.EntraObjectId!.Value)), cancellationToken);
    }

    public Task<IReadOnlyList<PersonContact>> HoldersOfAsync(ErpRole role, CancellationToken cancellationToken)
    {
        if (role == ErpRole.Administrator)
        {
            return ReadAsync(context.Users.Where(u => u.IsAdministrator), cancellationToken);
        }

        return User.IsAssignable(role)
            ? ReadAsync(context.Users.Where(u => u.Roles.Any(held => held == role)), cancellationToken)
            : throw new ArgumentOutOfRangeException(nameof(role), role, "The ERP does not know who holds this role.");
    }

    private static async Task<IReadOnlyList<PersonContact>> ReadAsync(IQueryable<User> people, CancellationToken cancellationToken) =>
        await people
            .AsNoTracking()
            .Where(u => u.EntraObjectId != null && u.Status == UserStatus.Active)
            .Select(u => new PersonContact(u.EntraObjectId!.Value, u.DisplayName, u.WorkEmail))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
}
