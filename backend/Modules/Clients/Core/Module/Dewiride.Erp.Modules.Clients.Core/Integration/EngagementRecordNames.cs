using System.Globalization;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Identity.Users.Contracts.Designations;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Integration;

// A deleted contract keeps its name in the history. A rate is named by its designation and the day it applies from, which no other rate
// of the contract shares; a rate or a milestone taken off the contract leaves no row to name it by, and its record says what it was.
internal sealed class EngagementRecordNames : IRecordNames
{
    private readonly CoreDbContext _context;

    private readonly IDesignations _designations;

    private readonly string _engagements;

    private readonly string _rates;

    private readonly string _milestones;

    public EngagementRecordNames(CoreDbContext context, IDesignations designations)
    {
        _context = context;
        _designations = designations;
        _engagements = ChangeKeys.Of<Engagement>(context);
        _rates = ChangeKeys.Of<EngagementRate>(context);
        _milestones = ChangeKeys.Of<EngagementMilestone>(context);
        EntityTypes = new HashSet<string>(StringComparer.Ordinal) { _engagements, _rates, _milestones };
    }

    public IReadOnlySet<string> EntityTypes { get; }

    public async Task<IReadOnlyDictionary<Guid, string>> NamesAsync(string entityType, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);

        if (string.Equals(entityType, _engagements, StringComparison.Ordinal))
        {
            var engagementIds = ids.Select(EngagementId.From).ToList();
            var engagements = await _context.Engagements
                .AsNoTracking()
                .IncludeDeleted()
                .Where(e => engagementIds.Contains(e.Id))
                .Select(e => new { e.Id, e.Name })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return engagements.ToDictionary(e => e.Id.Value, e => e.Name);
        }

        if (string.Equals(entityType, _milestones, StringComparison.Ordinal))
        {
            var milestoneIds = ids.Select(EngagementMilestoneId.From).ToList();
            var milestones = await _context.EngagementMilestones
                .AsNoTracking()
                .Where(m => milestoneIds.Contains(m.Id))
                .Select(m => new { m.Id, m.Name })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            return milestones.ToDictionary(m => m.Id.Value, m => m.Name);
        }

        return string.Equals(entityType, _rates, StringComparison.Ordinal)
            ? await RateNamesAsync(ids, cancellationToken).ConfigureAwait(false)
            : throw new ArgumentException($"{nameof(EngagementRecordNames)} names {_engagements}, {_rates} and {_milestones} only, not {entityType}.", nameof(entityType));
    }

    private async Task<IReadOnlyDictionary<Guid, string>> RateNamesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        var rateIds = ids.Select(EngagementRateId.From).ToList();
        var rates = await _context.EngagementRates
            .AsNoTracking()
            .Where(r => rateIds.Contains(r.Id))
            .Select(r => new { r.Id, r.DesignationId, r.EffectiveFrom })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
        var designations = (await _designations.EntriesOfAsync([.. rates.Select(r => r.DesignationId).Distinct()], cancellationToken).ConfigureAwait(false))
            .ToDictionary(entry => entry.Id, entry => entry.Name);

        return rates
            .Where(r => designations.ContainsKey(r.DesignationId))
            .ToDictionary(r => r.Id.Value, r => string.Create(CultureInfo.InvariantCulture, $"{designations[r.DesignationId]} from {r.EffectiveFrom:dd-MM-yyyy}"));
    }
}
