using Dewiride.Erp.BuildingBlocks.Approvals.Domain;
using Dewiride.Erp.BuildingBlocks.Approvals.Persistence;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Numbering.Domain;
using Dewiride.Erp.BuildingBlocks.Numbering.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.ArchitectureRules.Rules.Persistence;

// A building block lends a module's context its tables, so what it keeps of a module's change commits with that change: a number,
// a request for approval, an email. The context maps each table as its configuration does, so the module and the building block meet
// in the same rows, and leaves it out of its migrations, which only the owner's create.
public class LentTableRules(ArchitectureScope scope) : ScopedRules(scope)
{
    internal static readonly LentTable[] Tables =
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
        using var scope = Scope.Services.CreateScope();
        var registrations = Scope.Services.GetRequiredService<DbContextCatalog>().Registrations;

        var problems = registrations
            .SelectMany(registration => TableProblems(DesignTimeModelOf((DbContext)scope.ServiceProvider.GetRequiredService(registration.ContextType)), registration.ContextType))
            .ToList();

        AssertNone(problems);
        Assert.All(Tables, lent => Assert.Contains(registrations, registration => registration.ContextType == lent.Owner));
    }

    // Whether a table is left out of the migrations is kept in the design-time model alone.
    internal static IModel DesignTimeModelOf(DbContext context) => context.GetService<IDesignTimeModel>().Model;

    internal static List<string> TableProblems(IModel model, Type contextType)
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

    internal sealed record LentTable(Type Type, string Schema, string Table, Type Owner);
}
