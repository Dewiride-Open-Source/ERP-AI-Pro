using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain;

internal readonly record struct EngagementId(Guid Value) : IStronglyTypedId<EngagementId>
{
    public static EngagementId Create() => new(Guid.CreateVersion7());

    public static EngagementId From(Guid value) => new(value);
}
