using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.BuildingBlocks.Email.Domain;

public readonly record struct EmailMessageId(Guid Value) : IStronglyTypedId<EmailMessageId>
{
    public static EmailMessageId Create() => new(Guid.CreateVersion7());

    public static EmailMessageId From(Guid value) => new(value);
}
