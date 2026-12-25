using Dewiride.Erp.ArchitectureRules.Rules.Persistence;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Persistence;

namespace Dewiride.Erp.ArchitectureTests.Rules.Persistence;

public sealed class PersistenceTests(CommunityScope scope) : PersistenceRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void ForeignEntityTypes_ProbeContexts_AcceptTheSharedTablesAndRefuseAnotherAssemblysType()
    {
        using var recording = new ProbeContexts.Recording();
        using var foreign = new ProbeContexts.Foreign();
        using var borrowing = new ProbeContexts.Borrowing();

        Assert.Empty(ForeignEntityTypes(recording.Model, typeof(ProbeContexts.Recording)));
        Assert.Empty(ForeignEntityTypes(borrowing.Model, typeof(ProbeContexts.Borrowing)));
        Assert.Contains(ProbeContexts.Foreign.BagName, Assert.Single(ForeignEntityTypes(foreign.Model, typeof(ProbeContexts.Foreign))), StringComparison.Ordinal);
    }
}
