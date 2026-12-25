using System.Reflection;

namespace Dewiride.Erp.ArchitectureRules;

// xUnit runs a rule set only where a test project declares a public class of it, so a project that lacks one passes without
// checking anything of that set.
public static class RuleSets
{
    private static readonly Type[] All = [.. typeof(ScopedRules).Assembly.GetTypes().Where(type => type.IsSubclassOf(typeof(ScopedRules)))];

    public static IReadOnlyList<string> WithoutAClassIn(Assembly testProject)
    {
        ArgumentNullException.ThrowIfNull(testProject);

        var classes = testProject.GetExportedTypes().Where(type => !type.IsAbstract).ToList();

        return [.. All.Where(rules => !classes.Exists(type => type.IsSubclassOf(rules))).Select(rules => rules.Name).Order(StringComparer.Ordinal)];
    }
}
