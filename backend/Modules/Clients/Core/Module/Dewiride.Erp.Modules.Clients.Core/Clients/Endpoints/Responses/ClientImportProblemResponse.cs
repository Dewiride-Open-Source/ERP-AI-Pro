namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;

/// <summary>What is wrong with a row of a file.</summary>
/// <param name="Row">Place of the row in the request, counted from 0.</param>
/// <param name="Member">Field of the client the problem is with, such as gstin.</param>
/// <param name="Message">What is wrong with it.</param>
internal sealed record ClientImportProblemResponse(int Row, string Member, string Message);
