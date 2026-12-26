namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

internal sealed record RateEntry(Guid DesignationId, RateUnit Unit, decimal Amount, DateOnly EffectiveFrom);
