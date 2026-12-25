namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Endpoints.Responses;

/// <summary>The details of one note.</summary>
/// <param name="Id">Identifier of the note.</param>
/// <param name="Name">Name of the note.</param>
internal sealed record NoteResponse(Guid Id, string Name);
