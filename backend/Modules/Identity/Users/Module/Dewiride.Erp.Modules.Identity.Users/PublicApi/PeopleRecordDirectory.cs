using Dewiride.Erp.BuildingBlocks.Kernel.Access;
using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Dewiride.Erp.Modules.Identity.Users.People.Domain;
using Dewiride.Erp.Modules.Identity.Users.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Identity.Users.PublicApi;

internal sealed class PeopleRecordDirectory(UsersDbContext context) : IPeopleRecords
{
    public async Task<IReadOnlyList<PersonRecord>> RecordsOfAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(personIds);
        if (personIds.Count == 0)
        {
            return [];
        }

        var wanted = personIds.Select(UserId.From).ToList();
        var people = await context.Users
            .IncludeDeleted()
            .AsNoTracking()
            .Where(u => wanted.Contains(u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.WorkEmail, u.Roles, u.IsAdministrator, IsActive = u.Status == UserStatus.Active && !u.IsDeleted })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return [.. people.Select(u => new PersonRecord(u.Id.Value, u.DisplayName, u.WorkEmail, RolesOf(u.Roles, u.IsAdministrator), u.IsActive))];
    }

    private static IReadOnlyList<ErpRole> RolesOf(IReadOnlyList<ErpRole> assigned, bool isAdministrator)
    {
        var roles = assigned.Where(User.IsAssignable);

        return isAdministrator ? [.. roles, ErpRole.Administrator] : [.. roles];
    }
}
