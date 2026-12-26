using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

// What the client pays for an hour or a day of one designation, from one day until the day its next rate starts. A contract has one
// rate of a designation from any one day, so the designation and the day name the rate.
internal sealed class EngagementRate : Entity<EngagementRateId>, IAuditable
{
    private EngagementRate(EngagementRateId id)
        : base(id)
    {
    }

    public EngagementId EngagementId { get; private set; }

    public Guid DesignationId { get; private set; }

    public RateUnit Unit { get; private set; }

    public Money Amount { get; private set; }

    public DateOnly EffectiveFrom { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAt { get; private set; }

    public Guid? ModifiedBy { get; private set; }

    public static EngagementRate Agree(EngagementId engagement, AgreedRate rate)
    {
        ArgumentNullException.ThrowIfNull(rate);

        var agreed = new EngagementRate(EngagementRateId.Create())
        {
            EngagementId = engagement,
            DesignationId = rate.DesignationId,
            EffectiveFrom = rate.EffectiveFrom,
        };
        agreed.Reprice(rate);

        return agreed;
    }

    public void Reprice(AgreedRate rate)
    {
        ArgumentNullException.ThrowIfNull(rate);

        Unit = rate.Unit;
        Amount = rate.Amount;
    }
}
