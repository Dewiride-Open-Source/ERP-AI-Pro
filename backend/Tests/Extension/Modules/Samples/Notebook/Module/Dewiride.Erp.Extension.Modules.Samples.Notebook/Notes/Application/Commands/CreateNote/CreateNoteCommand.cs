using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application.Commands.CreateNote;

internal sealed record CreateNoteCommand(string Name) : ICommand<Guid>;
