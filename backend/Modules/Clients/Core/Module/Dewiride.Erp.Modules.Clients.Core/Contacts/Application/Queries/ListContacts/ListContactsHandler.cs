using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Filtering;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Sorting;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.Queries;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Queries.ListContacts;

internal sealed class ListContactsHandler(CoreDbContext context) : IQueryHandler<ListContactsQuery, PagedResult<ContactDetails>>
{
    private static readonly SortableFields<Contact> Sortable = new SortableFields<Contact>()
        .Add("name", c => c.Name);

    private static readonly FilterableFields<Contact> Filterable = new FilterableFields<Contact>()
        .Add("name", c => c.Name);

    private static readonly SortRequest ByName = new([new SortTerm("name", SortDirection.Ascending)]);

    public async Task<Result<PagedResult<ContactDetails>>> HandleAsync(ListContactsQuery query, CancellationToken cancellationToken)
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

        var client = ClientId.From(query.ClientId);
        if (!await context.Clients.AnyAsync(c => c.Id == client, cancellationToken).ConfigureAwait(false))
        {
            return ClientErrors.NotFound;
        }

        var page = await context.Contacts
            .AsNoTracking()
            .Where(c => c.ClientId == client)
            .ApplyFilter(filter.Value)
            .ApplySort(sort.Value, c => c.Id)
            .ToPagedResultAsync(query.Request.Page, cancellationToken)
            .ConfigureAwait(false);

        return page.Map(ContactDetails.From);
    }
}
