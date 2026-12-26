using Dewiride.Erp.BuildingBlocks.Kernel.Domain;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;

internal readonly record struct LetterOfUndertakingId(Guid Value) : IStronglyTypedId<LetterOfUndertakingId>
{
    public static LetterOfUndertakingId Create() => new(Guid.CreateVersion7());

    public static LetterOfUndertakingId From(Guid value) => new(value);
}
