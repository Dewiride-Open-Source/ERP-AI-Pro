using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Persistence.Migrations;

public sealed class DatabaseMigratorTests
{
    private const string Id = "20261226093000_TidyNames";

    [Fact]
    public void Constructor_OneMigrationUnderTwoIdsAndTwoSchemas_IsAccepted()
    {
        using var provider = Build(services => services
            .AddCodeMigration<TidyNames>(Id, "finance_sales")
            .AddCodeMigration<TidyNames>("20261227093000_TidyNamesAgain", "finance_sales")
            .AddCodeMigration<TidyNames>(Id, "finance_payroll"));

        Assert.NotNull(provider.GetRequiredService<DatabaseMigrator>());
    }

    [Fact]
    public void Constructor_SameIdTwiceInOneSchema_ThrowsNamingBoth()
    {
        using var provider = Build(services => services
            .AddCodeMigration<TidyNames>(Id, "finance_sales")
            .AddCodeMigration<TidyNames>(Id.ToUpperInvariant(), "Finance_Sales"));

        var failure = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<DatabaseMigrator>());

        Assert.Contains("finance_sales", failure.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains(Id, failure.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_SchemaOfNoContext_ThrowsNamingIt()
    {
        using var provider = Build(services => services.AddCodeMigration<TidyNames>(Id, "finance_sails"));

        var failure = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<DatabaseMigrator>());

        Assert.Contains("finance_sails", failure.Message, StringComparison.Ordinal);
        Assert.Contains(Id, failure.Message, StringComparison.Ordinal);
    }

    private static ServiceProvider Build(Action<IServiceCollection> register)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(new DbContextRegistration(typeof(string), "finance_sales"))
            .AddSingleton(new DbContextRegistration(typeof(int), "finance_payroll"))
            .AddSingleton<DbContextCatalog>()
            .AddSingleton<DatabaseMigrator>();
        register(services);

        return services.BuildServiceProvider();
    }

    private sealed class TidyNames : ICodeMigration
    {
        public Task<bool> StepAsync(DbContext context, CancellationToken cancellationToken) => Task.FromResult(true);
    }
}
