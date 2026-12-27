namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;

/// <summary>A row of a file whose client the company has already.</summary>
/// <param name="Row">Place of the row in the request, counted from 0.</param>
/// <param name="LegalName">Legal name of the client that has its GSTIN.</param>
internal sealed record KnownClientResponse(int Row, string LegalName);
