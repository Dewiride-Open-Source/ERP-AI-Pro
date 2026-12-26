using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;

namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.Shared;

internal sealed record RecordedChange(
    ChangeOperation Operation,
    string EntityType,
    Guid EntityId,
    string? EntityName,
    string SubjectType,
    Guid SubjectId,
    string? SubjectName,
    Guid ActorId,
    IReadOnlyList<RecordedValue> Changes);
