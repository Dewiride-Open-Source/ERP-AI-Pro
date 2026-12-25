using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Domain;

internal static class NoteErrors
{
    public static readonly Error NameRequired = Field("note.name-required", nameof(Note.Name), "The name of the note must not be empty.");

    public static readonly Error NameTooLong = Field("note.name-too-long", nameof(Note.Name), $"The name of the note has at most {Note.NameMaxLength} characters.");

    public static readonly Error NotFound = Error.NotFound("note.not-found", "No note has this id.");

    private static Error Field(string code, string member, string message) =>
        Error.Validation(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal) { [member] = [message] });
}
