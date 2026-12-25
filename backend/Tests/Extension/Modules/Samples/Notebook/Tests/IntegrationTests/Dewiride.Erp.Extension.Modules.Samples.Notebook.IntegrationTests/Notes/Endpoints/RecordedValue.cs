using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Notes.Endpoints;

internal sealed record RecordedValue(string Property, ChangeValueKind Kind, string? Before, string? After);
