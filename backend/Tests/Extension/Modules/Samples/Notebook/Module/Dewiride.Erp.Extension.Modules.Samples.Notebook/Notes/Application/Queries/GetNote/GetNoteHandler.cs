using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application.Queries.GetNote;

internal sealed class GetNoteHandler(NotebookDbContext context) : IQueryHandler<GetNoteQuery, NoteDetails>
{
    public async Task<Result<NoteDetails>> HandleAsync(GetNoteQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var id = NoteId.From(query.Id);
        var found = await context.Notes.AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, cancellationToken).ConfigureAwait(false);

        return found is null ? NoteErrors.NotFound : NoteDetails.From(found);
    }
}
