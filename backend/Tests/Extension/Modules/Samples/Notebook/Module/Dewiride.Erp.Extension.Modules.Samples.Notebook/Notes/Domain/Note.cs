using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;

internal sealed class Note : AggregateRoot<NoteId>, IAuditable
{
    public const int NameMaxLength = 100;

    private Note(NoteId id)
        : base(id)
    {
    }

    public string Name { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAt { get; private set; }

    public Guid? ModifiedBy { get; private set; }

    public static Result<Note> Create(string name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return NoteErrors.NameRequired;
        }

        if (trimmed.Length > NameMaxLength)
        {
            return NoteErrors.NameTooLong;
        }

        return new Note(NoteId.Create()) { Name = trimmed };
    }
}
