using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

internal sealed record RecordedValue(
    string Property,
    ChangeValueKind Kind,
    string? Before,
    string? After,
    string? Reference = null,
    string? BeforeName = null,
    string? AfterName = null);
