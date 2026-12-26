using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Filtering;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Sorting;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Persistence.Queries;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Identity.Users.Contracts.People;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Queries.ListEngagements;

// Running contracts come first, then those that have not started, then those that have ended, and within each the one that started
// last. Where a contract stands depends on the day the list is read, so the order is made for each reading.
internal sealed class ListEngagementsHandler(CoreDbContext context, IPeopleRecords people, TimeProvider timeProvider)
    : IQueryHandler<ListEngagementsQuery, PagedResult<EngagementSummary>>
{
    private static readonly FilterableFields<Engagement> Filterable = new FilterableFields<Engagement>()
        .Add("name", e => e.Name);

    private static readonly SortRequest RunningFirst = new([new SortTerm("state", SortDirection.Ascending), new SortTerm("startsOn", SortDirection.Descending)]);

    public async Task<Result<PagedResult<EngagementSummary>>> HandleAsync(ListEngagementsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var today = IndianStandardTime.Today(timeProvider);
        var sort = (query.Request.Sort.Terms.Count == 0 ? RunningFirst : query.Request.Sort).Resolve(SortableOn(today));
        if (sort.IsFailure)
        {
            return sort.Error!;
        }

        var filter = query.Request.Filter.Resolve(Filterable);
        if (filter.IsFailure)
        {
            return filter.Error!;
        }

        var client = ClientId.From(query.ClientId);
        if (!await context.Clients.AnyAsync(c => c.Id == client, cancellationToken).ConfigureAwait(false))
        {
            return ClientErrors.NotFound;
        }

        var page = await context.Engagements
            .AsNoTracking()
            .Include(e => e.Milestones)
            .Where(e => e.ClientId == client)
            .ApplyFilter(filter.Value)
            .ApplySort(sort.Value, e => e.Id)
            .ToPagedResultAsync(query.Request.Page, cancellationToken)
            .ConfigureAwait(false);
        var responsible = page.Items.Count == 0
            ? []
            : (await people.RecordsOfAsync([.. page.Items.Select(e => e.ResponsibleId).Distinct()], cancellationToken).ConfigureAwait(false)).ToDictionary(person => person.Id, person => person.DisplayName);

        return page.Map(engagement => new EngagementSummary(
            engagement.Id.Value,
            engagement.Name,
            engagement.StartsOn,
            engagement.EndsOn,
            EngagementStates.Of(engagement.StartsOn, engagement.EndsOn, today),
            BillingMethods.ToBilling(engagement.Billing),
            engagement.Currency.Code,
            engagement.Billing == BillingMethod.Milestones ? engagement.Milestones.Sum(milestone => milestone.Amount.Amount) : engagement.Amount?.Amount,
            responsible.GetValueOrDefault(engagement.ResponsibleId)));
    }

    private static SortableFields<Engagement> SortableOn(DateOnly today) => new SortableFields<Engagement>()
        .Add("state", e => e.EndsOn < today ? 3 : e.StartsOn > today ? 2 : 1)
        .Add("startsOn", e => e.StartsOn)
        .Add("name", e => e.Name);
}
