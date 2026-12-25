using Dewiride.Erp.ArchitectureRules.Rules;

namespace Dewiride.Erp.ArchitectureTests.Rules;

public sealed class ModuleBoundaryTests(CommunityScope scope) : ModuleBoundaryRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void Solution_LoadsTheReferenceModule()
    {
        Assert.Contains(Scope.ModuleImplementations, assembly => assembly.GetName().Name == "Dewiride.Erp.Modules.Platform.SystemInfo");
    }
}
