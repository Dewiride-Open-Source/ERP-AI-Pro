using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Persistence;

public sealed class UncapturedModelChangeTests
{
    private const string Schema = "test_schema";

    private const string UnreachableServer = "Server=127.0.0.1,1;Database=ErpAiPro;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;Connect Timeout=1";

    [Theory]
    [InlineData(DatabaseProvider.SqlServer)]
    [InlineData(DatabaseProvider.AzureSql)]
    public async Task MigrateAsync_TableNoMigrationCreatesAndASnapshotOfAnOlderEfCore_ThrowsBeforeConnecting(DatabaseProvider provider)
    {
        var builder = new DbContextOptionsBuilder<WidgetContext>();
        ModuleDbContextRegistration.Configure(builder, new DatabaseOptions { ConnectionString = UnreachableServer, Provider = provider }, Schema);
        await using var context = new WidgetContext(builder.Options);

        var refusal = await Assert.ThrowsAsync<InvalidOperationException>(() => context.Database.MigrateAsync(TestContext.Current.CancellationToken));

        Assert.Contains(nameof(RelationalEventId.OldMigrationVersionWarning), refusal.Message, StringComparison.Ordinal);
    }

    private sealed class WidgetContext(DbContextOptions<WidgetContext> options) : ModuleDbContext(options, UncapturedModelChangeTests.Schema)
    {
        public DbSet<Widget> Widgets => Set<Widget>();
    }

    private sealed class Widget
    {
        public Guid Id { get; init; }
    }

    [DbContext(typeof(WidgetContext))]
    [Migration("20260922000000_InitialWidgets")]
    private sealed class InitialWidgets : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
        }
    }

    [DbContext(typeof(WidgetContext))]
    private sealed class WidgetContextModelSnapshot : ModelSnapshot
    {
        protected override void BuildModel(ModelBuilder modelBuilder) => modelBuilder.HasAnnotation("ProductVersion", "10.0.15");
    }
}
