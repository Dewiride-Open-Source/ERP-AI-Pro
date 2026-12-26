using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;

internal readonly record struct GstRegistrationId(Guid Value) : IStronglyTypedId<GstRegistrationId>
{
    public static GstRegistrationId Create() => new(Guid.CreateVersion7());

    public static GstRegistrationId From(Guid value) => new(value);
}
