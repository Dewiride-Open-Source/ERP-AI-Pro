using System;
using System.Diagnostics.CodeAnalysis;
using System.Linq;

namespace Dewiride.Erp.BuildingBlocks.Kernel.Taxation;

// CGST Rule 10(1): two characters for the State code, ten for the PAN or TAN, two for the entity code and one checksum
// character. Only the form is checked, because no official source publishes how the checksum character is computed.
public static class Gstins
{
    public const int Length = 15;

    public const int StateCodeLength = 2;

    public static string Tidy(string? text) => TaxIdentifiers.Tidy(text);

    public static bool TryNormalise(string? text, [NotNullWhen(true)] out string? gstin)
    {
        gstin = null;
        var typed = Tidy(text);
        if (typed.Length != Length || !typed.All(char.IsAsciiLetterOrDigit) || !typed.Take(StateCodeLength).All(char.IsAsciiDigit))
        {
            return false;
        }

        gstin = typed;

        return true;
    }

    public static string StateCodeOf(string gstin)
    {
        ArgumentNullException.ThrowIfNull(gstin);

        return gstin[..StateCodeLength];
    }
}
