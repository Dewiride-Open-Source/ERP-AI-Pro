using Dewiride.Erp.BuildingBlocks.Persistence.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Dewiride.Erp.BuildingBlocks.Persistence.Migrations;

// Every step takes one lock and asks the history again, so two migrators started together make each step once, and a step whose
// commit reached the database although its answer was lost is not made twice.
internal static class CodeMigrationRunner
{
    public const string LockPrefix = "code-migrations.";

    public static async Task<int> RunAsync(DbContext context, ICodeMigration migration, CodeMigrationRegistration registration, TimeSpan lockTimeout, CancellationToken cancellationToken)
    {
        var strategy = context.Database.CreateExecutionStrategy();
        var steps = 0;
        bool complete;
        do
        {
            complete = await strategy.ExecuteAsync(token => StepAsync(context, migration, registration, lockTimeout, token), cancellationToken).ConfigureAwait(false);
            steps++;
        }
        while (!complete);

        return steps;
    }

    private static async Task<bool> StepAsync(DbContext context, ICodeMigration migration, CodeMigrationRegistration registration, TimeSpan lockTimeout, CancellationToken cancellationToken)
    {
        context.ChangeTracker.Clear();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        if (!await TransactionLocks.TryAcquireExclusiveAsync(context, LockPrefix + registration.Schema, lockTimeout, cancellationToken).ConfigureAwait(false))
        {
            throw new InvalidOperationException($"Another migrator holds the code migrations of the schema {registration.Schema}, so {registration.Id} did not run.");
        }

        var applied = await context.Database.GetAppliedMigrationsAsync(cancellationToken).ConfigureAwait(false);
        if (applied.Contains(registration.Id, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        var complete = await migration.StepAsync(context, cancellationToken).ConfigureAwait(false);
        if (complete)
        {
            var entry = context.GetService<IHistoryRepository>().GetInsertScript(new HistoryRow(registration.Id, ProductInfo.GetVersion()));
            await context.Database.ExecuteSqlRawAsync(entry, cancellationToken).ConfigureAwait(false);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        return complete;
    }
}
