using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Engagements.Domain;

internal static class EngagementEntries
{
    public static readonly DateOnly FirstDay = new(2027, 1, 4);

    public static readonly DateOnly LastDay = new(2027, 6, 30);

    public static readonly Guid Developer = Guid.CreateVersion7();

    public static readonly Guid Designer = Guid.CreateVersion7();

    public static EngagementEntry FixedPrice { get; } = new(
        Name: "Website rebuild",
        StartsOn: FirstDay,
        EndsOn: LastDay,
        Billing: BillingMethod.FixedPrice,
        Amount: 250_000m,
        Rates: [],
        Milestones: [],
        OrderNumber: "PO-2027-014",
        OrderDate: new DateOnly(2026, 12, 21),
        ResponsibleId: Guid.CreateVersion7(),
        ReminderDays: 30);

    public static EngagementEntry Monthly { get; } = FixedPrice with { Billing = BillingMethod.Monthly, Amount = 40_000.50m };

    public static EngagementEntry TimeWorked { get; } = FixedPrice with
    {
        Billing = BillingMethod.TimeWorked,
        Amount = null,
        Rates =
        [
            new RateEntry(Developer, RateUnit.Hour, 2_500m, FirstDay),
            new RateEntry(Developer, RateUnit.Hour, 2_750.50m, new DateOnly(2027, 4, 1)),
            new RateEntry(Designer, RateUnit.Day, 18_000m, FirstDay),
        ],
    };

    public static EngagementEntry InMilestones { get; } = FixedPrice with
    {
        Billing = BillingMethod.Milestones,
        Amount = null,
        Milestones =
        [
            new MilestoneEntry(Id: null, "Design approved", 75_000m, new DateOnly(2027, 2, 15)),
            new MilestoneEntry(Id: null, "Site live", 175_000m, LastDay),
        ],
    };

    public static EngagementEntry Of(string billing) => billing switch
    {
        nameof(BillingMethod.FixedPrice) => FixedPrice,
        nameof(BillingMethod.Monthly) => Monthly,
        nameof(BillingMethod.TimeWorked) => TimeWorked,
        nameof(BillingMethod.Milestones) => InMilestones,
        _ => throw new ArgumentOutOfRangeException(nameof(billing), billing, "No contract is billed this way."),
    };
}
