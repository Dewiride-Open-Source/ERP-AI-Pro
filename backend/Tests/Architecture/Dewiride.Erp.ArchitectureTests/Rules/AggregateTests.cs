using Dewiride.Erp.ArchitectureRules.Rules;

namespace Dewiride.Erp.ArchitectureTests.Rules;

public sealed class AggregateTests(CommunityScope scope) : AggregateRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void AggregateRoots_OfTheCommunity_AreFound() => Assert.NotEmpty(AggregateRoots());
}
