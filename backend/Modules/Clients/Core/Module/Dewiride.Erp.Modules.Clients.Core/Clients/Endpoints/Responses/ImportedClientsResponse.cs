namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;

/// <summary>What an import did.</summary>
/// <param name="Added">Rows that were added as clients.</param>
/// <param name="Known">Rows whose GSTIN a client had already, which was left as it was.</param>
internal sealed record ImportedClientsResponse(int Added, int Known);
