using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Application;

internal static class GstRegistrationLimits
{
    // A number may be typed in groups, with spaces and hyphens between them.
    public const int GstinInputMaxLength = 32;

    public const int LetterNumberInputMaxLength = 100;

    public const int FinancialYearLength = 7;

    public const int VersionMaxLength = RecordVersion.InputMaxLength;
}
