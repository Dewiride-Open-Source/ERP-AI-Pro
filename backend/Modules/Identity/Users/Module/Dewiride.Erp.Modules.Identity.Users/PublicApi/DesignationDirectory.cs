using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Dewiride.Erp.Modules.Identity.Users.Contracts.Designations;
using Dewiride.Erp.Modules.Identity.Users.Designations.Domain;
using Dewiride.Erp.Modules.Identity.Users.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Identity.Users.PublicApi;

internal sealed class DesignationDirectory(UsersDbContext context) : IDesignations
{
    public async Task<IReadOnlyList<DesignationEntry>> EntriesOfAsync(IReadOnlyCollection<Guid> designationIds, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(designationIds);
        if (designationIds.Count == 0)
        {
            return [];
        }

        var wanted = designationIds.Select(DesignationId.From).ToList();
        var designations = await context.Designations
            .IncludeDeleted()
            .AsNoTracking()
            .Where(d => wanted.Contains(d.Id))
            .Select(d => new { d.Id, d.Name, d.IsDeleted })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return [.. designations.Select(d => new DesignationEntry(d.Id.Value, d.Name, d.IsDeleted))];
    }
}
