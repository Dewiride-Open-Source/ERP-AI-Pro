using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Application;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Endpoints.Requests;

public sealed record CreateNoteRequest(
    [property: Description("Name of the note; spaces at either end are left out.")]
    [property: Required]
    [property: StringLength(NoteLimits.NameMaxLength)]
    string? Name);
