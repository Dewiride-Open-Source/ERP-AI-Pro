using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Persistence;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Identity.Users.Contracts.Designations;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Queries.GetEngagement;

internal sealed class GetEngagementHandler(CoreDbContext context, IPeopleRecords people, IDesignations designations, TimeProvider timeProvider)
    : IQueryHandler<GetEngagementQuery, EngagementDetails>
{
    public async Task<Result<EngagementDetails>> HandleAsync(GetEngagementQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var client = ClientId.From(query.ClientId);
        if (!await context.Clients.AnyAsync(c => c.Id == client, cancellationToken).ConfigureAwait(false))
        {
            return ClientErrors.NotFound;
        }

        var id = EngagementId.From(query.Id);
        var engagement = await context.Engagements
            .AsNoTracking()
            .WithRatesAndMilestones()
            .SingleOrDefaultAsync(e => e.ClientId == client && e.Id == id, cancellationToken)
            .ConfigureAwait(false);
        if (engagement is null)
        {
            return EngagementErrors.NotFound;
        }

        var responsible = (await people.RecordsOfAsync([engagement.ResponsibleId], cancellationToken).ConfigureAwait(false)).SingleOrDefault();

        return new EngagementDetails(
            engagement.Id.Value,
            engagement.Name,
            engagement.StartsOn,
            engagement.EndsOn,
            EngagementStates.Of(engagement.StartsOn, engagement.EndsOn, IndianStandardTime.Today(timeProvider)),
            BillingMethods.ToBilling(engagement.Billing),
            engagement.Currency.Code,
            engagement.Amount?.Amount,
            await RatesOfAsync(engagement, cancellationToken).ConfigureAwait(false),
            MilestonesOf(engagement),
            engagement.OrderNumber,
            engagement.OrderDate,
            engagement.ResponsibleId,
            responsible?.DisplayName,
            responsible is { IsActive: true },
            engagement.ReminderDays,
            RecordVersion.Encode(engagement.RowVersion));
    }

    private static IReadOnlyList<MilestoneDetails> MilestonesOf(Engagement engagement) =>
    [
        .. engagement.Milestones
            .OrderBy(milestone => milestone.ExpectedOn)
            .ThenBy(milestone => milestone.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(milestone => milestone.Id.Value)
            .Select(milestone => new MilestoneDetails(milestone.Id.Value, milestone.Name, milestone.Amount.Amount, milestone.ExpectedOn)),
    ];

    private async Task<IReadOnlyList<RateDetails>> RatesOfAsync(Engagement engagement, CancellationToken cancellationToken)
    {
        if (engagement.Rates.Count == 0)
        {
            return [];
        }

        var ids = engagement.Rates.Select(rate => rate.DesignationId).Distinct().ToList();
        var names = (await designations.EntriesOfAsync(ids, cancellationToken).ConfigureAwait(false)).ToDictionary(entry => entry.Id, entry => entry.Name);

        return
        [
            .. engagement.Rates
                .Select(rate => new RateDetails(rate.DesignationId, names.GetValueOrDefault(rate.DesignationId), RateUnits.ToRateUnit(rate.Unit), rate.Amount.Amount, rate.EffectiveFrom))
                .OrderBy(rate => rate.DesignationName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(rate => rate.DesignationId)
                .ThenBy(rate => rate.EffectiveFrom),
        ];
    }
}
