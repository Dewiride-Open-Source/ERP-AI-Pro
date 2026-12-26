using System.Text;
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
        var tidied = Tidied(name ?? string.Empty);
        if (tidied.Length == 0)
        {
            return NoteErrors.NameRequired;
        }

        if (tidied.Length > NameMaxLength)
        {
            return NoteErrors.NameTooLong;
        }

        return new Note(NoteId.Create()) { Name = tidied };
    }

    // Normal form C writes a few letters, such as the Devanagari qa, as two characters, so a name of the greatest length can
    // grow past it and then stays as it is.
    public void TidyName()
    {
        var tidied = Tidied(Name);
        if (tidied.Length <= NameMaxLength)
        {
            Name = tidied;
        }
    }

    // Two names a person reads as the same are the same characters: Unicode's normal form C, and one space for any white space.
    private static string Tidied(string name) => string.Join(' ', name.Normalize(NormalizationForm.FormC).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
