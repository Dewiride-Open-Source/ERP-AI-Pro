using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Domain.Rates;

internal readonly record struct EngagementRateId(Guid Value) : IStronglyTypedId<EngagementRateId>
{
    public static EngagementRateId Create() => new(Guid.CreateVersion7());

    public static EngagementRateId From(Guid value) => new(value);
}
