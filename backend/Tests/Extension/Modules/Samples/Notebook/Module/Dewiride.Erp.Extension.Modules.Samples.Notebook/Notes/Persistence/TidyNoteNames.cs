using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Persistence;

// Gives the notes saved before Note.Create tidied names the names it would give them today. SQL Server knows no normal form of
// Unicode, so the program does it, all notes in one step, and each name it changes is recorded as the system's.
internal sealed class TidyNoteNames : ICodeMigration
{
    public const string Id = "20261226110000_TidyNoteNames";

    public async Task<bool> StepAsync(DbContext context, CancellationToken cancellationToken)
    {
        await foreach (var note in context.Set<Note>().AsAsyncEnumerable().WithCancellation(cancellationToken).ConfigureAwait(false))
        {
            note.TidyName();
        }

        await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

        return true;
    }
}
