using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Dewiride.Erp.BuildingBlocks.Kernel.Contact;

public static class PhoneNumbers
{
    // ITU-T Recommendation E.164 allows at most 15 digits after the plus sign.
    public const int MaxLength = 16;

    private const int MinDigits = 8;

    private const string IndianCountryCode = "91";

    private const int IndianNationalLength = 10;

    // A number written without its country code is read as an Indian one, ten digits with or without a leading 0, as the
    // national numbering plan of India writes them: a mobile number starts with 6, 7, 8 or 9, and a landline number is its
    // area code and the number of its exchange.
    public static bool TryNormalise(string? text, bool landlines, [NotNullWhen(true)] out string? number)
    {
        number = null;
        var typed = text?.Trim() ?? string.Empty;
        var international = typed.StartsWith('+');
        if (typed.Skip(international ? 1 : 0).Any(character => !char.IsAsciiDigit(character) && character is not (' ' or '-' or '(' or ')')))
        {
            return false;
        }

        var digits = new string([.. typed.Where(char.IsAsciiDigit)]);
        if (!international)
        {
            if (digits.Length == IndianNationalLength + 1 && digits[0] == '0')
            {
                digits = digits[1..];
            }

            if (digits.Length != IndianNationalLength || digits[0] < (landlines ? '1' : '6'))
            {
                return false;
            }

            digits = IndianCountryCode + digits;
        }

        if (digits.Length is < MinDigits or > MaxLength - 1 || digits[0] == '0')
        {
            return false;
        }

        number = "+" + digits;

        return true;
    }
}
