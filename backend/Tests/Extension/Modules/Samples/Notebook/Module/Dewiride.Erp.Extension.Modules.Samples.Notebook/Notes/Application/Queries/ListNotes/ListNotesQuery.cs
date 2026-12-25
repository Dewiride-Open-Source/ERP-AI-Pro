using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application.Queries.ListNotes;

internal sealed record ListNotesQuery(ListRequest Request) : IQuery<PagedResult<NoteDetails>>;
