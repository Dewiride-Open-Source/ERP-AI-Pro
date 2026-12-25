using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

internal readonly record struct ClientId(Guid Value) : IStronglyTypedId<ClientId>
{
    public static ClientId Create() => new(Guid.CreateVersion7());

    public static ClientId From(Guid value) => new(value);
}
