using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

internal sealed record RecordedChange(
    ChangeOperation Operation,
    string EntityType,
    Guid EntityId,
    string? EntityName,
    string SubjectType,
    string? SubjectName,
    Guid ActorId,
    IReadOnlyList<RecordedValue> Changes);
