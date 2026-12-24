using Dewiride.Erp.ArchitectureTests.Rules.Probes.Persistence;
using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Persistence;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Numbering.Domain;
using Dewiride.Erp.BuildingBlocks.Numbering.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Dewiride.Erp.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Dewiride.Erp.ArchitectureTests.Rules;

// A building block lends a module's context its tables, so what it keeps of a module's change commits with that change: a number,
// a request for approval, an email. The context maps each table as its configuration does, so the module and the building block meet
// in the same rows, and leaves it out of its migrations, which only the owner's create. A module's context converts the ids of the
// assemblies its module uses, which need not include every one a table names, so a lent table converts the ids of others itself.
public sealed class LentTableTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    private static readonly LentTable[] Tables =
    [
        new(typeof(NumberSeries), NumberingTables.Schema, NumberingTables.Series, typeof(NumberingDbContext)),
        new(typeof(NumberSeriesYear), NumberingTables.Schema, NumberingTables.Years, typeof(NumberingDbContext)),
        new(typeof(ApprovalRequest), ApprovalTables.Schema, ApprovalTables.Requests, typeof(ApprovalsDbContext)),
        new(typeof(ApprovalStep), ApprovalTables.Schema, ApprovalTables.Steps, typeof(ApprovalsDbContext)),
        new(typeof(EmailMessage), EmailTables.Schema, EmailTables.Messages, typeof(EmailDbContext)),
    ];

    [Fact]
    public void CatalogueContexts_MapEveryLentTableAsItsOwnerKeepsIt()
    {
        using var scope = factory.Services.CreateScope();
        var registrations = factory.Services.GetRequiredService<DbContextCatalog>().Registrations;

        var problems = registrations
            .SelectMany(registration => TableProblems(DesignTimeModelOf((DbContext)scope.ServiceProvider.GetRequiredService(registration.ContextType)), registration.ContextType))
            .ToList();

        Assert.Empty(problems);
        Assert.All(Tables, lent => Assert.Contains(registrations, registration => registration.ContextType == lent.Owner));
    }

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

    [Fact]
    public void LentTables_AContextThatConvertsTheIdsOfTheirOwnBuildingBlockAlone_MapsEachOfThem() =>
        Assert.All(Tables, lent =>
        {
            using var context = (DbContext)Activator.CreateInstance(typeof(ProbeContexts.Naming<>).MakeGenericType(lent.Type))!;

            Assert.NotNull(context.Model.FindEntityType(lent.Type));
        });

    // Whether a table is left out of the migrations is kept in the design-time model alone.
    private static IModel DesignTimeModelOf(DbContext context) => context.GetService<IDesignTimeModel>().Model;

    private static List<string> TableProblems(IModel model, Type contextType)
    {
        var problems = new List<string>();
        foreach (var (type, schema, table, owner) in Tables)
        {
            if (model.FindEntityType(type) is not { } entity)
            {
                continue;
            }

            if ((entity.GetSchema(), entity.GetTableName()) != (schema, table))
            {
                problems.Add($"{contextType.Name} maps {type.Name} to {entity.GetSchema()}.{entity.GetTableName()}, not {schema}.{table}");
            }
            else if (entity.IsTableExcludedFromMigrations() == (contextType == owner))
            {
                problems.Add(contextType == owner
                    ? $"{contextType.Name} leaves {schema}.{table} out of its migrations, which create it"
                    : $"{contextType.Name} creates {schema}.{table}, which only {owner.Name}'s migrations create");
            }
        }

        return problems;
    }

    private sealed record LentTable(Type Type, string Schema, string Table, Type Owner);
}
