namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

internal sealed record RateBody(Guid? DesignationId, string? Unit, decimal? Amount, DateOnly? EffectiveFrom);
