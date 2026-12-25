using System.Text.RegularExpressions;

namespace Dewiride.Erp.ArchitectureRules;

internal static partial class ModuleNames
{
    public static string Kebab(string pascal) => WordStart().Replace(pascal, "-").ToLowerInvariant();

    public static string Snake(string pascal) => WordStart().Replace(pascal, "_").ToLowerInvariant();

    [GeneratedRegex("(?<=[a-z0-9])(?=[A-Z])")]
    private static partial Regex WordStart();
}
