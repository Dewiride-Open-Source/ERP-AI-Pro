using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Responses;

/// <summary>What the client pays for an hour or a day of one designation, from one day until its next rate.</summary>
/// <param name="DesignationId">Identifier of the designation.</param>
/// <param name="DesignationName">Name of the designation; null when the company keeps no designation with this identifier.</param>
/// <param name="Unit">What the amount pays for: an hour or a day worked.</param>
/// <param name="Amount">Amount for the unit, in the currency of the contract.</param>
/// <param name="EffectiveFrom">Day the rate applies from.</param>
internal sealed record EngagementRateResponse(Guid DesignationId, string? DesignationName, EngagementRateUnit Unit, decimal Amount, DateOnly EffectiveFrom);
