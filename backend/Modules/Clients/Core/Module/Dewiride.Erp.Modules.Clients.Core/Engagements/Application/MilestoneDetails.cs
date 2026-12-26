namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal sealed record MilestoneDetails(Guid Id, string Name, decimal Amount, DateOnly ExpectedOn);
