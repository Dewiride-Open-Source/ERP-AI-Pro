using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;

// A part of the contract the client pays for once it is reached, on the day it is expected or another. A milestone keeps its id when
// its name, amount or day changes, so whatever names it goes on naming the same one.
internal sealed class EngagementMilestone : Entity<EngagementMilestoneId>, IAuditable
{
    private EngagementMilestone(EngagementMilestoneId id)
        : base(id)
    {
    }

    public EngagementId EngagementId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public Money Amount { get; private set; }

    public DateOnly ExpectedOn { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAt { get; private set; }

    public Guid? ModifiedBy { get; private set; }

    public static EngagementMilestone Agree(EngagementId engagement, AgreedMilestone milestone)
    {
        var agreed = new EngagementMilestone(EngagementMilestoneId.Create()) { EngagementId = engagement };
        agreed.Describe(milestone);

        return agreed;
    }

    public void Describe(AgreedMilestone milestone)
    {
        ArgumentNullException.ThrowIfNull(milestone);

        Name = milestone.Name;
        Amount = milestone.Amount;
        ExpectedOn = milestone.ExpectedOn;
    }
}
