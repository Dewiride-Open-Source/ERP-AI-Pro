namespace Dewiride.Erp.BuildingBlocks.UnitTests.Authentication.Graph;

internal sealed record GraphRequest(
    HttpMethod Method,
    Uri Address,
    string? ConsistencyLevel,
    string? Authorization,
    string? ContentType,
    long? ContentLength,
    string? Body);
