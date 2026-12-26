using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal sealed record RateDetails(Guid DesignationId, string? DesignationName, EngagementRateUnit Unit, decimal Amount, DateOnly EffectiveFrom);
