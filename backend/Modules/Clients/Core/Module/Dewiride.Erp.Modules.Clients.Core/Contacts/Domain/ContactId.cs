using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;

internal readonly record struct ContactId(Guid Value) : IStronglyTypedId<ContactId>
{
    public static ContactId Create() => new(Guid.CreateVersion7());

    public static ContactId From(Guid value) => new(value);
}
