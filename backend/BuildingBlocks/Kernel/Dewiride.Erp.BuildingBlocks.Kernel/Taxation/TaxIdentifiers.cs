using System.Linq;

namespace Dewiride.Erp.BuildingBlocks.Kernel.Taxation;

// People copy these numbers in groups and in either case, so spaces and hyphens are left out and letters are capitals.
internal static class TaxIdentifiers
{
    public static string Tidy(string? text) =>
        text is null ? string.Empty : new string([.. text.Where(character => !char.IsWhiteSpace(character) && character != '-').Select(char.ToUpperInvariant)]);
}
