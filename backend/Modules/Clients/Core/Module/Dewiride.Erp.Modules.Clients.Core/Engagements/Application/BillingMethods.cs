using Dewiride.Erp.Modules.Clients.Core.Contracts.Engagements;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application;

internal static class BillingMethods
{
    public static BillingMethod ToMethod(EngagementBilling billing) => billing switch
    {
        EngagementBilling.TimeWorked => BillingMethod.TimeWorked,
        EngagementBilling.FixedPrice => BillingMethod.FixedPrice,
        EngagementBilling.Monthly => BillingMethod.Monthly,
        EngagementBilling.Milestones => BillingMethod.Milestones,
        _ => throw new ArgumentOutOfRangeException(nameof(billing), billing, null),
    };

    public static EngagementBilling ToBilling(BillingMethod method) => method switch
    {
        BillingMethod.TimeWorked => EngagementBilling.TimeWorked,
        BillingMethod.FixedPrice => EngagementBilling.FixedPrice,
        BillingMethod.Monthly => EngagementBilling.Monthly,
        BillingMethod.Milestones => EngagementBilling.Milestones,
        _ => throw new ArgumentOutOfRangeException(nameof(method), method, null),
    };
}
