using Dewiride.Erp.ArchitectureRules;
using Dewiride.Erp.ArchitectureRules.Rules;
using Dewiride.Erp.ArchitectureRules.Rules.Persistence;
using Dewiride.Erp.Testing;

namespace Dewiride.Erp.ArchitectureTests;

public sealed class RuleSetTests
{
    [Fact]
    public void WithoutAClassIn_ThisProject_IsEmpty() =>
        Assert.Empty(RuleSets.WithoutAClassIn(typeof(RuleSetTests).Assembly));

    [Fact]
    public void WithoutAClassIn_AnAssemblyThatDeclaresNone_NamesEveryRuleSet()
    {
        var missing = RuleSets.WithoutAClassIn(typeof(ErpApiFactory).Assembly);

        Assert.Equal(
            [
                nameof(AggregateRules), nameof(ApprovalRules), nameof(ChangeRecordRules), nameof(FieldProtectionRules), nameof(IntegrationEventRules), nameof(JobRules), nameof(LayerRules),
                nameof(LentTableRules), nameof(ModuleBoundaryRules), nameof(ModuleCatalogRules), nameof(PersistenceRules), nameof(RequestRecordRules), nameof(SourceLayoutRules),
            ],
            missing);
    }
}
