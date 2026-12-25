using Dewiride.Erp.ArchitectureRules.Rules.Persistence;
using Dewiride.Erp.ArchitectureTests.Rules.Probes.Persistence;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Numbering.Domain;
using Dewiride.Erp.BuildingBlocks.Numbering.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.ArchitectureTests.Rules.Persistence;

public sealed class LentTableTests(CommunityScope scope) : LentTableRules(scope), IClassFixture<CommunityScope>
{
    [Fact]
    public void TableProblems_AContextMappingTheTablesAsConfigured_HasNone()
    {
        using var context = new ProbeContexts.Borrowing();

        Assert.Empty(TableProblems(DesignTimeModelOf(context), typeof(ProbeContexts.Borrowing)));
    }

    [Fact]
    public void TableProblems_AContextThatRenamesATable_IsReported()
    {
        using var context = new ProbeContexts.Renaming();

        Assert.Equal([$"{nameof(ProbeContexts.Renaming)} maps {nameof(NumberSeriesYear)} to probe_renaming.Years, not {NumberingTables.Schema}.{NumberingTables.Years}"], TableProblems(DesignTimeModelOf(context), typeof(ProbeContexts.Renaming)));
    }

    [Fact]
    public void TableProblems_AContextThatWouldCreateATable_IsReported()
    {
        using var context = new ProbeContexts.Creating();

        Assert.Equal([$"{nameof(ProbeContexts.Creating)} creates {EmailTables.Schema}.{EmailTables.Messages}, which only {nameof(EmailDbContext)}'s migrations create"], TableProblems(DesignTimeModelOf(context), typeof(ProbeContexts.Creating)));
    }

    // A module's context converts the ids of the assemblies its module uses, which need not include every one a table names, so a lent
    // table converts the ids of others itself.
    [Fact]
    public void LentTables_AContextThatConvertsTheIdsOfTheirOwnBuildingBlockAlone_MapsEachOfThem() =>
        Assert.All(Tables, lent =>
        {
            using var context = (DbContext)Activator.CreateInstance(typeof(ProbeContexts.Naming<>).MakeGenericType(lent.Type))!;

            Assert.NotNull(context.Model.FindEntityType(lent.Type));
        });
}
