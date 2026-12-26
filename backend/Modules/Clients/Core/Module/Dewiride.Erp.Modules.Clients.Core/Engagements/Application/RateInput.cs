using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal sealed record RateInput(Guid DesignationId, EngagementRateUnit Unit, decimal Amount, DateOnly EffectiveFrom)
{
    public RateEntry ToEntry() => new(DesignationId, RateUnits.ToUnit(Unit), Amount, EffectiveFrom);
}
