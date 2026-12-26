using Dewiride.Erp.BuildingBlocks.Kernel.Time;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application;

internal sealed record LetterOfUndertakingDetails(FinancialYear FinancialYear, string Number, string Version)
{
    public static LetterOfUndertakingDetails From(LetterOfUndertaking letter)
    {
        ArgumentNullException.ThrowIfNull(letter);

        return new(letter.FinancialYear, letter.Number, RecordVersion.Encode(letter.RowVersion));
    }
}
