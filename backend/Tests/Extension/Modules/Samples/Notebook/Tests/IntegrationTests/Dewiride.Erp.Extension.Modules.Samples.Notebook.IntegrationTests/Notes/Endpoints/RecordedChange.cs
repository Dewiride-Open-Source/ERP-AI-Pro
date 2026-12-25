using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Notes.Endpoints;

internal sealed record RecordedChange(
    ChangeOperation Operation,
    string EntityType,
    Guid EntityId,
    string SubjectType,
    string? SubjectName,
    Guid ActorId,
    IReadOnlyList<RecordedValue> Changes);
