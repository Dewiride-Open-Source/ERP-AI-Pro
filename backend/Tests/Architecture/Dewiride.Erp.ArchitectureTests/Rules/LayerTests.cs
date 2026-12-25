using Dewiride.Erp.ArchitectureRules;
using Dewiride.Erp.ArchitectureRules.Rules;
using Dewiride.Erp.Testing.Sql;

namespace Dewiride.Erp.ArchitectureTests.Rules;

// A rule that finds nothing to look at passes, so the Community, whose building blocks use everything the rules watch, shows here that
// they see it.
public sealed class LayerTests(CommunityScope scope) : LayerRules(scope), IClassFixture<CommunityScope>
{
    private const string MigratorCompositionAssembly = "Dewiride.Erp.Host.Composition.Migrator";

    [Fact]
    public void WatchedTypes_OfTheCommunity_AreSeen()
    {
        Assert.NotEmpty(UsersOf(AzureStorageTypes));
        Assert.NotEmpty(UsersOf(ChangeRecordType));
        Assert.Contains(UsersOf(SqlClientTypes), IsOfABuildingBlock);
        Assert.Contains(UsersOf(AdoNetTypes), IsOfABuildingBlock);
    }

    [Fact]
    public void WatchedCalls_OfTheCommunity_AreSeen()
    {
        var tracking = EntityFrameworkCalls(TrackingTypes).ToList();

        Assert.Contains(EntityFrameworkCalls(ContextTypes), call => call.Method is "Add" or "Remove");
        Assert.Contains(RawSqlCalls(), call => IsOfABuildingBlock(call.Caller));
        Assert.All(TrackingTypes, declaringType => Assert.Contains(tracking, call => call.DeclaringType == declaringType));
        Assert.Contains(tracking, call => call.Method == StateSetter && IsOfABuildingBlock(call.Caller));
    }

    [Theory]
    [InlineData(IdentityWebLibrary, AuthenticationAssembly)]
    [InlineData(KeyVaultKeysLibrary, AuthenticationAssembly)]
    [InlineData(KeyRingWrappingLibrary, AuthenticationAssembly)]
    [InlineData(SqlServerCacheLibrary, CachingAssembly)]
    public void WatchedLibraries_OfTheCommunity_AreReferencedByTheirBuildingBlock(string library, string owner) =>
        Assert.Equal([owner], AssembliesReferencing(library));

    [Fact]
    public void JobRunner_OfTheCommunity_IsComposedByTheApiAndByNoMigratorOrTestHost()
    {
        Assert.Contains(Scope.Assemblies, assembly => assembly.GetName().Name == MigratorCompositionAssembly);
        Assert.Equal([ApiCompositionAssembly], JobRunnerComposers([.. Scope.Assemblies, typeof(TestDatabaseHost).Assembly]));
    }

    private static bool IsOfABuildingBlock(string type) => type.StartsWith($"{ArchitectureScope.CommunityRoot}.BuildingBlocks.", StringComparison.Ordinal);
}
