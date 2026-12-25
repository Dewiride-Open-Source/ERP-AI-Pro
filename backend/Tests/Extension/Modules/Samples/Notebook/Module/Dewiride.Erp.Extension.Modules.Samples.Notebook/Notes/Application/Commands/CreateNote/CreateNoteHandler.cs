using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Persistence;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application.Commands.CreateNote;

internal sealed class CreateNoteHandler(NotebookDbContext context) : ICommandHandler<CreateNoteCommand, Guid>
{
    public Task<Result<Guid>> HandleAsync(CreateNoteCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var created = Note.Create(command.Name);
        if (created.IsFailure)
        {
            return Task.FromResult<Result<Guid>>(created.Error!);
        }

        context.Notes.Add(created.Value);

        return Task.FromResult<Result<Guid>>(created.Value.Id.Value);
    }
}
