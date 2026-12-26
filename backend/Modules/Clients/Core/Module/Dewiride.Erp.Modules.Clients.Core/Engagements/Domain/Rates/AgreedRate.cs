using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

internal sealed record AgreedRate(Guid DesignationId, RateUnit Unit, Money Amount, DateOnly EffectiveFrom)
{
    public bool IsOf(EngagementRate rate)
    {
        ArgumentNullException.ThrowIfNull(rate);

        return rate.DesignationId == DesignationId && rate.EffectiveFrom == EffectiveFrom;
    }
}
