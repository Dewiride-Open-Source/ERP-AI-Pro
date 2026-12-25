using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Dewiride.Erp.BuildingBlocks.Kernel.Taxation;

// Income Tax Department, "Tax Deduction/Collection Account Number": four letters, five digits, then a letter.
public static class Tans
{
    public const int Length = 10;

    private const int LeadingLetters = 4;

    private const int Digits = 5;

    public static bool TryNormalise(string? text, [NotNullWhen(true)] out string? tan)
    {
        tan = null;
        var typed = TaxIdentifiers.Tidy(text);
        if (typed.Length != Length
            || !typed.Take(LeadingLetters).All(char.IsAsciiLetter)
            || !typed.Skip(LeadingLetters).Take(Digits).All(char.IsAsciiDigit)
            || !char.IsAsciiLetter(typed[^1]))
        {
            return false;
        }

        tan = typed;

        return true;
    }
}
