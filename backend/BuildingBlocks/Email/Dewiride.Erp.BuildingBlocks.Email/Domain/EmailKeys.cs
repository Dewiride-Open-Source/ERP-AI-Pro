using System.Text.RegularExpressions;

namespace Dewiride.Erp.BuildingBlocks.Email.Domain;

// A key is built from ids and dates, never from names, and its characters leave out spaces and @, so no email address fits one.
// Keys compare without regard to case, as the database's collation compares them.
internal static partial class EmailKeys
{
    public const int MaxLength = 200;

    public static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

    public static bool IsWellFormed(string? key) => key is not null && Pattern().IsMatch(key);

    [GeneratedRegex(@"^[A-Za-z0-9._:+\-]{1,200}\z")]
    private static partial Regex Pattern();
}
