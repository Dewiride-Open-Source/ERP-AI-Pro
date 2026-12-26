using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Milestones;

internal readonly record struct EngagementMilestoneId(Guid Value) : IStronglyTypedId<EngagementMilestoneId>
{
    public static EngagementMilestoneId Create() => new(Guid.CreateVersion7());

    public static EngagementMilestoneId From(Guid value) => new(value);
}
