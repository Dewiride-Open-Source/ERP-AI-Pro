using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;

internal readonly record struct NoteId(Guid Value) : IStronglyTypedId<NoteId>
{
    public static NoteId Create() => new(Guid.CreateVersion7());

    public static NoteId From(Guid value) => new(value);
}
