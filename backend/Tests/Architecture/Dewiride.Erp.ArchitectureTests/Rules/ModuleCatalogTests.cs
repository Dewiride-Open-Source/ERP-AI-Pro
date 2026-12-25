using Dewiride.Erp.ArchitectureRules.Rules;

namespace Dewiride.Erp.ArchitectureTests.Rules;

public sealed class ModuleCatalogTests(CommunityScope scope) : ModuleCatalogRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void ModuleDescriptors_OfTheCommunity_DeclarePermissions() => Assert.NotEmpty(Scope.Modules.SelectMany(module => module.Descriptor.Permissions));
}
