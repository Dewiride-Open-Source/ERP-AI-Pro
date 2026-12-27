namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;

/// <summary>What an import would do. A row that neither list names would be added as a client.</summary>
/// <param name="Known">Rows whose GSTIN a client has already, which an import leaves as it is.</param>
/// <param name="Problems">What keeps a row from being added; while there is one, an import adds no client at all.</param>
internal sealed record CheckedClientImportResponse(IReadOnlyList<KnownClientResponse> Known, IReadOnlyList<ClientImportProblemResponse> Problems);
