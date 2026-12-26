using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal static class RateUnits
{
    public static RateUnit ToUnit(EngagementRateUnit unit) => unit switch
    {
        EngagementRateUnit.Hour => RateUnit.Hour,
        EngagementRateUnit.Day => RateUnit.Day,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null),
    };

    public static EngagementRateUnit ToRateUnit(RateUnit unit) => unit switch
    {
        RateUnit.Hour => EngagementRateUnit.Hour,
        RateUnit.Day => EngagementRateUnit.Day,
        _ => throw new ArgumentOutOfRangeException(nameof(unit), unit, null),
    };
}
