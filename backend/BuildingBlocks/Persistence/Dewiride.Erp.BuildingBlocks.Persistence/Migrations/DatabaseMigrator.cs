using Dewiride.Erp.BuildingBlocks.Persistence.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Migrations;

public sealed partial class DatabaseMigrator
{
    private static readonly TimeSpan LockTimeout = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly DbContextCatalog _catalog;

    private readonly ILookup<string, CodeMigrationRegistration> _codeMigrations;

    private readonly ILogger<DatabaseMigrator> _logger;

    public DatabaseMigrator(IServiceScopeFactory scopeFactory, DbContextCatalog catalog, IEnumerable<CodeMigrationRegistration> codeMigrations, ILogger<DatabaseMigrator> logger)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(codeMigrations);

        var list = codeMigrations.OrderBy(migration => migration.Id, StringComparer.OrdinalIgnoreCase).ToList();
        var duplicate = list.GroupBy(migration => (migration.Schema.ToUpperInvariant(), migration.Id.ToUpperInvariant())).FirstOrDefault(group => group.Count() > 1)?.First();
        if (duplicate is not null)
        {
            throw new InvalidOperationException($"The schema {duplicate.Schema} has the code migration {duplicate.Id} more than once.");
        }

        var homeless = list.Find(migration => !catalog.Registrations.Any(registration => string.Equals(registration.Schema, migration.Schema, StringComparison.OrdinalIgnoreCase)));
        if (homeless is not null)
        {
            throw new InvalidOperationException($"The code migration {homeless.Id} names the schema {homeless.Schema}, which no DbContext of this program owns.");
        }

        _scopeFactory = scopeFactory;
        _catalog = catalog;
        _codeMigrations = list.ToLookup(migration => migration.Schema, StringComparer.OrdinalIgnoreCase);
        _logger = logger;
    }

    public async Task MigrateAllAsync(CancellationToken cancellationToken)
    {
        foreach (var registration in _catalog.Registrations)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var context = ContextOf(scope.ServiceProvider, registration);
            var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
            await context.Database.MigrateAsync(cancellationToken);
            LogMigrated(registration.Schema, pending.Count);
        }

        foreach (var registration in _catalog.Registrations)
        {
            foreach (var migration in _codeMigrations[registration.Schema])
            {
                await RunAsync(registration, migration, cancellationToken);
            }
        }
    }

    public async Task<IReadOnlyList<MigrationStatus>> GetStatusAsync(CancellationToken cancellationToken)
    {
        var status = new List<MigrationStatus>();
        foreach (var registration in _catalog.Registrations)
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var context = ContextOf(scope.ServiceProvider, registration);
            var defined = context.Database.GetMigrations().Concat(_codeMigrations[registration.Schema].Select(migration => migration.Id));
            var applied = await context.Database.GetAppliedMigrationsAsync(cancellationToken);
            status.Add(MigrationStatus.Of(registration.Schema, defined, applied));
        }

        return status;
    }

    private async Task RunAsync(DbContextRegistration registration, CodeMigrationRegistration migration, CancellationToken cancellationToken)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var context = ContextOf(scope.ServiceProvider, registration);
        if (context.Database.GetMigrations().Contains(migration.Id, StringComparer.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"{registration.ContextType.Name} has a migration of the id {migration.Id}, which the code migration {migration.MigrationType.Name} uses too.");
        }

        var applied = await context.Database.GetAppliedMigrationsAsync(cancellationToken);
        if (applied.Contains(migration.Id, StringComparer.OrdinalIgnoreCase))
        {
            return;
        }

        var steps = await CodeMigrationRunner.RunAsync(context, (ICodeMigration)scope.ServiceProvider.GetRequiredService(migration.MigrationType), migration, LockTimeout, cancellationToken);
        LogCodeMigrated(registration.Schema, migration.Id, steps);
    }

    private static DbContext ContextOf(IServiceProvider services, DbContextRegistration registration) => (DbContext)services.GetRequiredService(registration.ContextType);

    [LoggerMessage(Level = LogLevel.Information, Message = "Schema {Schema} is up to date after applying {AppliedCount} migration(s).")]
    private partial void LogMigrated(string schema, int appliedCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Schema {Schema} holds the code migration {Migration} after {StepCount} step(s).")]
    private partial void LogCodeMigrated(string schema, string migration, int stepCount);
}
