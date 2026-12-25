using Dewiride.Erp.BuildingBlocks.Application.Actors;
using Dewiride.Erp.BuildingBlocks.Application.DependencyInjection;
using Dewiride.Erp.BuildingBlocks.Application.Origins;
using Dewiride.Erp.BuildingBlocks.Auditing.Persistence;
using Dewiride.Erp.BuildingBlocks.Configuration.Sources;
using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.Idempotency.Persistence;
using Dewiride.Erp.BuildingBlocks.Idempotency.Storage;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Fakes;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.BuildingBlocks.Persistence.Conventions;
using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;
using Dewiride.Erp.BuildingBlocks.Persistence.Options;
using Dewiride.Erp.Testing.Encryption;
using Dewiride.Erp.Testing.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Time.Testing;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample;

public sealed class SampleDatabase : IAsyncLifetime
{
    private ServiceProvider? _provider;

    public string ConnectionString => SqlTestDatabase.Current.ConnectionString;

    public FakeTimeProvider Clock { get; } = new(new DateTimeOffset(2026, 9, 22, 6, 0, 0, TimeSpan.Zero));

    public TestActorContext Actor { get; } = new();

    public TestRequestOrigin Origin { get; } = new();

    public async ValueTask InitializeAsync()
    {
        var services = new ServiceCollection();

        // Marked as a test host, as ErpApiFactory marks its hosts: every fixture and factory in the process builds its own EF Core
        // internal service provider, and ModuleDbContextRegistration lets only a test host log, not throw, the warning raised past twenty.
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"{DatabaseOptions.SectionName}:ConnectionString"] = ConnectionString,
                [TestFieldProtection.EncryptionKeyKey] = TestFieldProtection.EncryptionKey,
                [ErpConfigurationSourceResolver.SourceSetting] = ErpConfigurationSourceResolver.InMemorySource,
            })
            .Build());
        services.AddLogging();
        services.AddSingleton<TimeProvider>(Clock);
        services.AddScoped<IActorContext>(_ => Actor);
        services.AddScoped<IRequestOrigin>(_ => Origin);
        services.AddErpPersistenceCore();
        services.AddModuleDbContext<SampleDbContext>(SampleDbContext.SchemaName);
        services.AddModuleDbContext<IdempotencyDbContext>(IdempotencyDbContext.SchemaName);
        services.AddScoped<IIdempotencyStore, SqlIdempotencyStore>();
        services.AddModuleDbContext<AuditingDbContext>(AuditingDbContext.SchemaName);
        services.AddHandlersFromAssembly(typeof(SampleDatabase).Assembly);
        _provider = services.BuildServiceProvider();

        await _provider.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(CancellationToken.None);
    }

    public IServiceScopeFactory ScopeFactory => Provider.GetRequiredService<IServiceScopeFactory>();

    private ServiceProvider Provider => _provider ?? throw new InvalidOperationException("The sample database has not been initialised.");

    public AsyncServiceScope CreateScope() => Provider.CreateAsyncScope();

    public SampleDbContext CreateContext(params IInterceptor[] interceptors) => CreateContext(Provider.GetRequiredService<IFieldProtector>(), interceptors);

    public SampleDbContext CreateContext(IFieldProtector protector, params IInterceptor[] interceptors)
    {
        var options = new DbContextOptionsBuilder<SampleDbContext>();
        ModuleDbContextRegistration.Configure(options, new DatabaseOptions { ConnectionString = ConnectionString }, SampleDbContext.SchemaName)
            .AddInterceptors([new AuditingSaveChangesInterceptor(Actor, Origin, Clock), new BulkWriteGuardInterceptor(), .. interceptors])
            .ConfigureWarnings(warnings => warnings.Log(CoreEventId.ManyServiceProvidersCreatedWarning));

        return new SampleDbContext(options.Options, protector);
    }

    public async Task AddAsync(SampleAggregate sample)
    {
        await using var scope = CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
        context.Samples.Add(sample);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async Task<SampleAggregate> FindAsync(SampleId id, bool includeDeleted = false)
    {
        await using var scope = CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();
        var query = includeDeleted ? context.Samples.IncludeDeleted() : context.Samples;

        return await query.AsNoTracking().SingleAsync(s => s.Id == id, TestContext.Current.CancellationToken);
    }

    public async Task<IReadOnlyList<ChangeRecord>> ChangeRecordsOfAsync(Guid entityId)
    {
        await using var scope = CreateScope();

        return await scope.ServiceProvider.GetRequiredService<AuditingDbContext>().ChangeRecords
            .AsNoTracking()
            .Where(record => record.EntityId == entityId)
            .OrderBy(record => record.OccurredAt)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        if (_provider is not null)
        {
            await _provider.DisposeAsync();
        }
    }
}
