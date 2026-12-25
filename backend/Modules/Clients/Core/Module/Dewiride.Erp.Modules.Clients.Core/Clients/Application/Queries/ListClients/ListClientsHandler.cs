using System.Linq.Expressions;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Filtering;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Sorting;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;
using Dewiride.Erp.BuildingBlocks.Persistence.Queries;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.Countries;
using Dewiride.Erp.Modules.Platform.ReferenceData.Contracts.IndianStates;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Queries.ListClients;

internal sealed class ListClientsHandler(CoreDbContext context, IIndianStates states, ICountries countries) : IQueryHandler<ListClientsQuery, PagedResult<ClientDetails>>
{
    private static readonly SortableFields<Client> Sortable = new SortableFields<Client>()
        .Add("legalName", c => c.LegalName)
        .Add("gstin", c => c.Gstin)
        .Add("paymentDays", c => c.PaymentDays)
        .Add("status", c => c.Status);

    private static readonly FilterableFields<Client> Filterable = new FilterableFields<Client>()
        .AddSearch("text", FoundBy)
        .Add("kind", c => c.Kind)
        .Add("status", c => c.Status);

    private static readonly SortRequest ByName = new([new SortTerm("legalName", SortDirection.Ascending)]);

    public async Task<Result<PagedResult<ClientDetails>>> HandleAsync(ListClientsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var sort = (query.Request.Sort.Terms.Count == 0 ? ByName : query.Request.Sort).Resolve(Sortable);
        if (sort.IsFailure)
        {
            return sort.Error!;
        }

        var filter = query.Request.Filter.Resolve(Filterable);
        if (filter.IsFailure)
        {
            return filter.Error!;
        }

        var page = await context.Clients
            .AsNoTracking()
            .ApplyFilter(filter.Value)
            .ApplySort(sort.Value, c => c.Id)
            .ToPagedResultAsync(query.Request.Page, cancellationToken)
            .ConfigureAwait(false);
        var names = await PlaceNames.ReadAsync(states, countries, cancellationToken).ConfigureAwait(false);

        return page.Map(client => ClientDetails.From(client, names));
    }

    // A GSTIN is kept without the spaces and hyphens people write it with, so it is looked for without them too.
    private static Expression<Func<Client, bool>> FoundBy(string text)
    {
        var gstin = Gstins.Tidy(text);

        return c => c.LegalName.Contains(text) || c.TradeName!.Contains(text) || (gstin.Length > 0 && c.Gstin!.Contains(gstin));
    }
}
