using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;

internal static class LetterOfUndertakingErrors
{
    public const string VersionMember = "Version";

    public static readonly Error YearInvalid = Field("letter-of-undertaking.year-invalid", nameof(LetterOfUndertaking.FinancialYear), "A financial year is written like 2026-27.");

    public static readonly Error NumberRequired = Field("letter-of-undertaking.number-required", nameof(LetterOfUndertaking.Number), "The number of the letter of undertaking must not be empty.");

    public static readonly Error NumberInvalid = Field("letter-of-undertaking.number-invalid", nameof(LetterOfUndertaking.Number), $"The number of a letter of undertaking has at most {LetterOfUndertaking.NumberMaxLength} letters, digits, slashes and hyphens.");

    public static readonly Error VersionInvalid = Field("letter-of-undertaking.version-invalid", VersionMember, "The version is not one the API issued for a letter of undertaking.");

    public static readonly Error NoRegistration = Error.Conflict("letter-of-undertaking.no-registration", "A letter of undertaking belongs to a GST number; enter the company's GST number first.");

    public static readonly Error NotFound = Error.NotFound("letter-of-undertaking.not-found", "No letter of undertaking is entered for this financial year.");

    public static Error YearOutOfRange(FinancialYear last) =>
        Field("letter-of-undertaking.year-out-of-range", nameof(LetterOfUndertaking.FinancialYear), $"A letter of undertaking is for a financial year from {LetterOfUndertaking.FirstYear} to {last}.");

    private static Error Field(string code, string member, string message) =>
        Error.Validation(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal) { [member] = [message] });
}
