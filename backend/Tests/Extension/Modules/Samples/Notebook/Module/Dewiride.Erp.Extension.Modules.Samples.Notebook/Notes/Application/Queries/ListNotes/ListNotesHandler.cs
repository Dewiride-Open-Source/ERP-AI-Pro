using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Filtering;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Sorting;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Persistence.Queries;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application.Queries.ListNotes;

internal sealed class ListNotesHandler(NotebookDbContext context) : IQueryHandler<ListNotesQuery, PagedResult<NoteDetails>>
{
    private static readonly SortableFields<Note> Sortable = new SortableFields<Note>()
        .Add("name", e => e.Name);

    private static readonly FilterableFields<Note> Filterable = new FilterableFields<Note>()
        .Add("name", e => e.Name);

    private static readonly SortRequest ByName = new([new SortTerm("name", SortDirection.Ascending)]);

    public async Task<Result<PagedResult<NoteDetails>>> HandleAsync(ListNotesQuery query, CancellationToken cancellationToken)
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

        var page = await context.Notes
            .AsNoTracking()
            .ApplyFilter(filter.Value)
            .ApplySort(sort.Value, e => e.Id)
            .ToPagedResultAsync(query.Request.Page, cancellationToken)
            .ConfigureAwait(false);

        return page.Map(NoteDetails.From);
    }
}
