using Dewiride.Erp.BuildingBlocks.Application.Queries;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application.Queries.GetNote;

internal sealed record GetNoteQuery(Guid Id) : IQuery<NoteDetails>;
