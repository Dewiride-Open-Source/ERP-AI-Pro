using System.Text.RegularExpressions;

namespace Dewiride.Erp.BuildingBlocks.Email.Domain;

internal static partial class EmailKinds
{
    public const int MaxLength = 128;

    public static bool IsWellFormed(string? kind) => kind is not null && kind.Length <= MaxLength && Pattern().IsMatch(kind);

    // \z rather than $, which would also match before a trailing line feed.
    [GeneratedRegex(@"^[a-z][a-z0-9]*(-[a-z0-9]+)*(\.[a-z][a-z0-9]*(-[a-z0-9]+)*){2}\z")]
    private static partial Regex Pattern();
}
