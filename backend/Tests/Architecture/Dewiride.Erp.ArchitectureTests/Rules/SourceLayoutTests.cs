using Dewiride.Erp.ArchitectureRules.Rules;

namespace Dewiride.Erp.ArchitectureTests.Rules;

public sealed class SourceLayoutTests(CommunityScope scope) : SourceLayoutRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void ModulesAndFiles_OfTheCommunity_AreFound()
    {
        Assert.NotEmpty(Scope.Source.ModuleFolders());
        Assert.NotEmpty(Scope.Source.SourceFiles());
    }
}
