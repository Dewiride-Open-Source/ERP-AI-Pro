using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Identity.Users.Contracts.Designations;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

// What the terms' own rules cannot see: that the person responsible is active and that each rate is for a designation the company
// has. Somebody who left since, or a designation deleted since, does not keep the other terms of the contract from being changed, so
// only a person and the designations the contract does not name yet are looked up.
internal sealed class EngagementTermsCheck(IPeopleRecords people, IDesignations designations)
{
    public async Task<Result<EngagementTerms>> CheckAsync(EngagementEntry entry, Currency currency, Engagement? changing, CancellationToken cancellationToken)
    {
        var read = EngagementTerms.From(entry, currency);
        if (read.IsFailure)
        {
            return read;
        }

        var terms = read.Value;
        if (terms.ResponsibleId != changing?.ResponsibleId
            && !(await people.RecordsOfAsync([terms.ResponsibleId], cancellationToken).ConfigureAwait(false)).Any(person => person.IsActive))
        {
            return EngagementErrors.ResponsibleNotActive;
        }

        var known = changing?.Rates.Select(rate => rate.DesignationId).ToHashSet() ?? [];
        var added = terms.Rates.Select(rate => rate.DesignationId).Where(id => !known.Contains(id)).Distinct().ToList();
        if (added.Count == 0)
        {
            return terms;
        }

        known.UnionWith((await designations.EntriesOfAsync(added, cancellationToken).ConfigureAwait(false)).Where(entry => !entry.IsDeleted).Select(entry => entry.Id));
        for (var index = 0; index < terms.Rates.Count; index++)
        {
            if (!known.Contains(terms.Rates[index].DesignationId))
            {
                return EngagementErrors.DesignationUnknown(index);
            }
        }

        return terms;
    }
}
