namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

internal sealed record MilestoneBody(Guid? Id, string? Name, decimal? Amount, DateOnly? ExpectedOn);
