using Dewiride.Erp.ArchitectureRules;

namespace Dewiride.Erp.Extension.ArchitectureTests;

public sealed class RuleSetTests
{
    [Fact]
    public void WithoutAClassIn_ThisProject_IsEmpty() =>
        Assert.Empty(RuleSets.WithoutAClassIn(typeof(RuleSetTests).Assembly));
}
