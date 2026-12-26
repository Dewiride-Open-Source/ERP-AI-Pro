using Dewiride.Erp.BuildingBlocks.Auditing.Persistence;
using Dewiride.Erp.BuildingBlocks.Configuration.Sources;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Fakes;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;
using Dewiride.Erp.BuildingBlocks.Persistence.Options;
using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;
using Dewiride.Erp.Testing.Sql;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Migrations;

public sealed class CodeMigrationTests
{
    private const string EarlierId = "20261226080000_Earlier";

    private const string LaterId = "20261226100000_Later";

    private static readonly string[] Names = ["first", "second", "third"];

    private static readonly string[] Marked = ["first+", "second+", "third+"];

    [Fact]
    public async Task MigrateAllAsync_CodeMigrationOverSavedRows_ChangesEachOnceAndIsCompleteAfterwards()
    {
        await using var database = await CreateFilledAsync();
        await using var provider = BuildProvider(database.ConnectionString, services => services.AddMarking());
        var migrator = provider.GetRequiredService<DatabaseMigrator>();
        Assert.Equal([MarkingRegistration.Id], (await StatusAsync(migrator)).Pending);

        await migrator.MigrateAllAsync(TestContext.Current.CancellationToken);
        await migrator.MigrateAllAsync(TestContext.Current.CancellationToken);

        Assert.Equal(Marked, await NamesAsync(provider));
        Assert.Equal(Names.Length + 1, provider.GetRequiredService<MarkingLog>().Steps);
        var status = await StatusAsync(migrator);
        Assert.Empty(status.Pending);
        Assert.Empty(status.Unknown);
    }

    [Fact]
    public async Task MigrateAllAsync_CutOffInAStep_KeepsTheStepsBeforeItAndGoesOnFromThere()
    {
        await using var database = await CreateFilledAsync();
        await using var interrupted = BuildProvider(database.ConnectionString, services => services.AddMarking(cutOffInStep: 2));
        await Assert.ThrowsAsync<InvalidOperationException>(() => interrupted.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken));
        Assert.Equal(1, (await NamesAsync(interrupted)).Count(Marked.Contains));
        Assert.Equal([MarkingRegistration.Id], (await StatusAsync(interrupted.GetRequiredService<DatabaseMigrator>())).Pending);

        await using var provider = BuildProvider(database.ConnectionString, services => services.AddMarking());
        await provider.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken);

        Assert.Equal(Marked, await NamesAsync(provider));
        Assert.Equal(Names.Length, provider.GetRequiredService<MarkingLog>().Steps);
    }

    [Fact]
    public async Task MigrateAllAsync_TransientFailureOfTheDatabase_RepeatsTheStepAndChangesEachRowOnce()
    {
        await using var database = await CreateFilledAsync();
        var failure = new TransientFailureInterceptor("[Samples]");
        await using var provider = BuildProvider(database.ConnectionString, services => services
            .AddMarking()
            .ConfigureDbContext<SampleDbContext>(options => options.AddInterceptors(failure)));

        await provider.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, failure.Failures);
        Assert.Equal(Marked, await NamesAsync(provider));
    }

    [Fact]
    public async Task MigrateAllAsync_TwoMigratorsAtOnce_ChangeEachRowOnce()
    {
        await using var database = await CreateFilledAsync();
        await using var first = BuildProvider(database.ConnectionString, services => services.AddMarking());
        await using var second = BuildProvider(database.ConnectionString, services => services.AddMarking());

        await Task.WhenAll(
            first.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken),
            second.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken));

        Assert.Equal(Marked, await NamesAsync(first));
        Assert.Equal(Names.Length + 1, first.GetRequiredService<MarkingLog>().Steps + second.GetRequiredService<MarkingLog>().Steps);
    }

    [Fact]
    public async Task MigrateAllAsync_SeveralCodeMigrations_RunInTheOrderOfTheirIdsAfterTheMigrationsOfEveryContext()
    {
        await using var database = await EmptyTestDatabase.CreateAsync();
        var log = new RunLog();
        await using var provider = BuildProvider(database.ConnectionString, services => services
            .AddSingleton(log)
            .AddCodeMigration<Later>(LaterId, SampleDbContext.SchemaName)
            .AddCodeMigration<Earlier>(EarlierId, SampleDbContext.SchemaName));

        await provider.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken);

        Assert.Equal([nameof(Earlier), nameof(Later)], log.Runs);
    }

    [Fact]
    public async Task MigrateAllAsync_CodeMigrationWithTheIdOfAMigration_ThrowsNamingBothWithoutRunningIt()
    {
        await using var database = await EmptyTestDatabase.CreateAsync();
        var log = new RunLog();
        var id = await FirstMigrationAsync(database.ConnectionString);
        await using var provider = BuildProvider(database.ConnectionString, services => services.AddSingleton(log).AddCodeMigration<Earlier>(id, SampleDbContext.SchemaName));

        var failure = await Assert.ThrowsAsync<InvalidOperationException>(() => provider.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken));

        Assert.Contains(id, failure.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(Earlier), failure.Message, StringComparison.Ordinal);
        Assert.Empty(log.Runs);
    }

    [Fact]
    public async Task GetStatusAsync_ProgramWithoutTheCodeMigration_ReportsItUnknown()
    {
        await using var database = await CreateFilledAsync();
        await using (var with = BuildProvider(database.ConnectionString, services => services.AddMarking()))
        {
            await with.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken);
        }

        await using var without = BuildProvider(database.ConnectionString);

        Assert.Equal([MarkingRegistration.Id], (await StatusAsync(without.GetRequiredService<DatabaseMigrator>())).Unknown);
    }

    [Fact]
    public async Task RunAsync_AnotherMigratorHoldsTheSchema_ThrowsWithoutAStep()
    {
        await using var database = await CreateFilledAsync();
        await using var provider = BuildProvider(database.ConnectionString, services => services.AddMarking());
        await using var holding = provider.CreateAsyncScope();
        await using var waiting = provider.CreateAsyncScope();
        var holder = holding.ServiceProvider.GetRequiredService<SampleDbContext>();
        await using var held = await holder.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
        Assert.True(await TransactionLocks.TryAcquireExclusiveAsync(holder, CodeMigrationRunner.LockPrefix + SampleDbContext.SchemaName, TimeSpan.Zero, TestContext.Current.CancellationToken));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CodeMigrationRunner.RunAsync(
            waiting.ServiceProvider.GetRequiredService<SampleDbContext>(),
            waiting.ServiceProvider.GetRequiredService<MarkSamples>(),
            new CodeMigrationRegistration(typeof(MarkSamples), MarkingRegistration.Id, SampleDbContext.SchemaName),
            lockTimeout: TimeSpan.Zero,
            TestContext.Current.CancellationToken));

        Assert.Equal(0, provider.GetRequiredService<MarkingLog>().Steps);
    }

    private static async Task<EmptyTestDatabase> CreateFilledAsync()
    {
        var database = await EmptyTestDatabase.CreateAsync();
        await using var provider = BuildProvider(database.ConnectionString);
        await provider.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(TestContext.Current.CancellationToken);
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
        context.Samples.AddRange(Names.Select(name => new SampleAggregate(SampleId.Create(), name, new Money(1m, Currency.Inr), new SampleAddress("1 Sample Street", "Pune"), DateTimeOffset.UnixEpoch)));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return database;
    }

    private static ServiceProvider BuildProvider(string connectionString, Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{DatabaseOptions.SectionName}:ConnectionString"] = connectionString,
                [ErpConfigurationSourceResolver.SourceSetting] = ErpConfigurationSourceResolver.InMemorySource,
            })
            .Build());
        services.AddLogging();
        services.AddErpPersistenceCore();
        services.AddModuleDbContext<SampleDbContext>(SampleDbContext.SchemaName);
        services.AddModuleDbContext<AuditingDbContext>(AuditingDbContext.SchemaName);
        configure?.Invoke(services);

        return services.BuildServiceProvider();
    }

    private static async Task<string> FirstMigrationAsync(string connectionString)
    {
        await using var provider = BuildProvider(connectionString);
        await using var scope = provider.CreateAsyncScope();

        return scope.ServiceProvider.GetRequiredService<SampleDbContext>().Database.GetMigrations().First();
    }

    private static async Task<List<string>> NamesAsync(ServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<SampleDbContext>().Samples.OrderBy(sample => sample.Name).Select(sample => sample.Name).ToListAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<MigrationStatus> StatusAsync(DatabaseMigrator migrator) =>
        (await migrator.GetStatusAsync(TestContext.Current.CancellationToken)).Single(status => status.Schema == SampleDbContext.SchemaName);

    private sealed class RunLog
    {
        public List<string> Runs { get; } = [];
    }

    // Every context maps the table of the change records, whose own context is migrated after the sample's.
    private abstract class Recorded(RunLog log) : ICodeMigration
    {
        public async Task<bool> StepAsync(DbContext context, CancellationToken cancellationToken)
        {
            Assert.Equal(0, await context.Set<ChangeRecord>().CountAsync(cancellationToken));
            log.Runs.Add(GetType().Name);

            return true;
        }
    }

    private sealed class Earlier(RunLog log) : Recorded(log);

    private sealed class Later(RunLog log) : Recorded(log);
}
