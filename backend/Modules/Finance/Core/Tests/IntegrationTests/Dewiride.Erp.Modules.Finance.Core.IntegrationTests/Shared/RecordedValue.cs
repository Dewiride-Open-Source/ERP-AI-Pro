using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;

namespace Dewiride.Erp.Modules.Finance.Core.IntegrationTests.Shared;

internal sealed record RecordedValue(string Property, ChangeValueKind Kind, string? Before, string? After);
