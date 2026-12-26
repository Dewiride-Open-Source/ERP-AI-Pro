namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;

// The id names a milestone the contract already has; a new one has none yet.
internal sealed record MilestoneEntry(Guid? Id, string? Name, decimal Amount, DateOnly ExpectedOn);
