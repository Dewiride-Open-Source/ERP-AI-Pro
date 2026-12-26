using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Time;

namespace Dewiride.Erp.Modules.Finance.Core.GstRegistrations.Domain;

// The letter of undertaking of CGST rule 96A, given in FORM GST RFD-11, under which the company invoices exports and supplies to
// Special Economic Zones without IGST. The GST portal takes one for a financial year and acknowledges it with a reference number
// (ARN), which counts as its acceptance (Circular 40/14/2018-GST). No official page fixes the length of that number, so only its
// characters and a generous length are checked.
internal sealed class LetterOfUndertaking : Entity<LetterOfUndertakingId>, IAuditable, IVersioned
{
    public const int NumberMaxLength = 50;

    // GST is in force from 1 July 2017.
    public static readonly FinancialYear FirstYear = new(2017);

    private LetterOfUndertaking(LetterOfUndertakingId id)
        : base(id)
    {
    }

    public GstRegistrationId RegistrationId { get; private set; }

    public FinancialYear FinancialYear { get; private set; }

    public string Number { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAt { get; private set; }

    public Guid? ModifiedBy { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    // The portal takes the letter of a year before that year begins, so the year after the current one is allowed.
    public static Result<LetterOfUndertaking> Enter(GstRegistrationId registration, FinancialYear year, string? number, FinancialYear currentYear)
    {
        if (year < FirstYear || year > currentYear.Next)
        {
            return LetterOfUndertakingErrors.YearOutOfRange(currentYear.Next);
        }

        var letter = new LetterOfUndertaking(LetterOfUndertakingId.Create()) { RegistrationId = registration, FinancialYear = year };
        var numbered = letter.Renumber(number);

        return numbered.IsFailure ? numbered.Error! : letter;
    }

    public Result Renumber(string? number)
    {
        var typed = Tidy(number);
        if (typed.Length == 0)
        {
            return LetterOfUndertakingErrors.NumberRequired;
        }

        if (typed.Length > NumberMaxLength || !typed.All(character => char.IsAsciiLetterOrDigit(character) || character is '/' or '-'))
        {
            return LetterOfUndertakingErrors.NumberInvalid;
        }

        Number = typed;

        return Result.Success();
    }

    // People copy the number in groups and in either case.
    private static string Tidy(string? number) =>
        number is null ? string.Empty : new string([.. number.Where(character => !char.IsWhiteSpace(character)).Select(char.ToUpperInvariant)]);
}
