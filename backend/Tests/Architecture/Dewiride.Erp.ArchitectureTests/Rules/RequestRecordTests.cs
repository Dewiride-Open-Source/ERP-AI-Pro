using Dewiride.Erp.ArchitectureRules.Rules;

namespace Dewiride.Erp.ArchitectureTests.Rules;

public sealed class RequestRecordTests(CommunityScope scope) : RequestRecordRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void RequestRecords_OfModulesAndBuildingBlocks_AreFound()
    {
        Assert.Contains(RequestRecords, type => type.Assembly.GetName().Name!.StartsWith(Scope.ModulesPrefix, StringComparison.Ordinal));
        Assert.Contains(RequestRecords, type => type.Assembly.GetName().Name!.StartsWith(Scope.BuildingBlocksPrefix, StringComparison.Ordinal));
    }
}
