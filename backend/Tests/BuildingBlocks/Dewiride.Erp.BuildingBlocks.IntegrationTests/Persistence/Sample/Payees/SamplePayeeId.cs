using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample.Payees;

public readonly record struct SamplePayeeId(Guid Value) : IStronglyTypedId<SamplePayeeId>
{
    public static SamplePayeeId Create() => new(Guid.CreateVersion7());

    public static SamplePayeeId From(Guid value) => new(value);
}
