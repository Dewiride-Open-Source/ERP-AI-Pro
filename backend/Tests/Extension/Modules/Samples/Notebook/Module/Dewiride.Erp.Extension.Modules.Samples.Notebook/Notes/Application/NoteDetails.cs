using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application;

internal sealed record NoteDetails(Guid Id, string Name)
{
    public static NoteDetails From(Note entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        return new(entity.Id.Value, entity.Name);
    }
}
