namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Responses;

/// <summary>A part of the contract the client pays for once it is reached.</summary>
/// <param name="Id">Identifier of the milestone, which a change of the contract names to keep it.</param>
/// <param name="Name">Name of the milestone.</param>
/// <param name="Amount">Amount of the milestone, in the currency of the contract.</param>
/// <param name="ExpectedOn">Day the milestone is expected to be reached.</param>
internal sealed record EngagementMilestoneResponse(Guid Id, string Name, decimal Amount, DateOnly ExpectedOn);
