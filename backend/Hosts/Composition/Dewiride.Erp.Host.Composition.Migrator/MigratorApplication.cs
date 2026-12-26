using System.Collections.Frozen;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using Dewiride.Erp.BuildingBlocks.Modules;
using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;
using Dewiride.Erp.BuildingBlocks.Persistence.Options;
using Dewiride.Erp.BuildingBlocks.Persistence.Retention;
using Dewiride.Erp.BuildingBlocks.Persistence.Seeding;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.Host.Composition.Migrator;

// The host is built but never started: starting it would run the modules' hosted services, which belong to the API. Every
// command first refuses a database that holds a migration this release does not know, because the release's seeders and sweeps
// were written for an older schema, and status refusing too tells a deployment that the database is ahead before it replaces
// anything. The retention sweeps run here alone, under the migrator's principal: the API's database user may not delete from
// the audit schema, and every retention sweep then runs in one step on one timer, while the API keeps its own expiry cleanups
// of idempotency keys, abandoned uploads and expired download links. migrate only logs a sweep that failed, because a deletion
// that can wait never stops a deployment; retain does nothing else, so it fails with the sweep and whatever schedules it sees
// the failure. Of the store's Key Vault references the host opens only the two connection strings and those its program names,
// so the migrator's principal is granted no other secret of the vault (ADR-0050).
public static partial class MigratorApplication
{
    public const string MigrateCommand = "migrate";

    public const string RetainCommand = "retain";

    public const string StatusCommand = "status";

    private static readonly string[] ConnectionStrings =
    [
        $"{DatabaseOptions.SectionName}:{nameof(DatabaseOptions.ConnectionString)}",
        $"{MigratorDatabaseOptions.SectionName}:{nameof(MigratorDatabaseOptions.MigratorConnectionString)}",
    ];

    // A program whose code migrations or seeders need a secret, such as the key that protects the values they save, names its
    // setting in furtherSecrets, and whoever runs it grants the migrator's principal that secret.
    public static async Task<int> RunAsync(IReadOnlyList<string> args, Assembly hostAssembly, IReadOnlyList<IModule> modules, IReadOnlyList<string>? furtherSecrets = null)
    {
        using var cancellation = new CancellationTokenSource();
        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, Cancel);
        using var terminate = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Cancel);

        return await RunAsync(args, hostAssembly, modules, furtherSecrets ?? [], configure: null, cancellation.Token).ConfigureAwait(false);

        void Cancel(PosixSignalContext context)
        {
            context.Cancel = true;
            cancellation.Cancel();
        }
    }

    internal static async Task<int> RunAsync(
        IReadOnlyList<string> args,
        Assembly hostAssembly,
        IReadOnlyList<IModule> modules,
        IReadOnlyList<string> furtherSecrets,
        Action<HostApplicationBuilder>? configure,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(hostAssembly);
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(furtherSecrets);

        var command = args.Count > 0 ? args[0] : null;
        if (command is not (MigrateCommand or RetainCommand or StatusCommand))
        {
            await Console.Error.WriteLineAsync(UsageOf(hostAssembly), CancellationToken.None).ConfigureAwait(false);
            return MigratorExitCodes.Usage;
        }

        IHost? built = null;
        try
        {
            built = BuildHost(args, hostAssembly, modules, furtherSecrets, configure);
            await built.Services.GetRequiredService<IAsyncStartupValidator>().ValidateAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (built is not null && cancellationToken.IsCancellationRequested)
        {
            LogCancelled(LoggerOf(built));
            built.Dispose();
            return MigratorExitCodes.Failed;
        }
        catch (Exception exception)
        {
            // Nothing has touched the database yet, so whatever failed while composing, loading the configuration store and its
            // Key Vault references or validating options is a configuration problem; no logger exists before the host does.
            built?.Dispose();
            await Console.Error.WriteLineAsync($"The migrator configuration is invalid: {exception}", CancellationToken.None).ConfigureAwait(false);
            return MigratorExitCodes.InvalidConfiguration;
        }

        using var host = built;
        var logger = LoggerOf(host);

        try
        {
            var status = await host.Services.GetRequiredService<DatabaseMigrator>().GetStatusAsync(cancellationToken).ConfigureAwait(false);
            var ahead = status.Where(schema => schema.Unknown.Count > 0).ToList();
            if (ahead.Count > 0)
            {
                ReportDatabaseAhead(ahead, command, logger);
                return MigratorExitCodes.DatabaseAhead;
            }

            return command switch
            {
                MigrateCommand => await MigrateAsync(host.Services, logger, cancellationToken).ConfigureAwait(false),
                RetainCommand => await RetainAsync(host.Services, logger, cancellationToken).ConfigureAwait(false),
                _ => ReportStatus(status, logger),
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            LogCancelled(logger);
            return MigratorExitCodes.Failed;
        }
        catch (Exception exception)
        {
            LogFailed(logger, exception);
            return MigratorExitCodes.Failed;
        }
    }

    internal static IReadOnlySet<string> KeyVaultReferencesOf(IReadOnlyList<string> furtherSecrets) => ConnectionStrings.Concat(furtherSecrets).ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    internal static string UsageOf(Assembly hostAssembly) => string.Join(
        Environment.NewLine,
        $"Usage: {hostAssembly.GetName().Name} {MigrateCommand}|{RetainCommand}|{StatusCommand} [--Key=Value configuration arguments]",
        "Exit codes:",
        ExitCodeLine(MigratorExitCodes.Succeeded, "succeeded"),
        ExitCodeLine(MigratorExitCodes.Failed, "failed or was cancelled"),
        ExitCodeLine(MigratorExitCodes.InvalidConfiguration, "the configuration could not be loaded or is invalid"),
        ExitCodeLine(MigratorExitCodes.MigrationsPending, $"migrations are pending ({StatusCommand})"),
        ExitCodeLine(MigratorExitCodes.DatabaseAhead, "the database holds a migration this release does not know, so nothing ran"),
        ExitCodeLine(MigratorExitCodes.Usage, $"the command is not {MigrateCommand}, {RetainCommand} or {StatusCommand}"));

    private static IHost BuildHost(IReadOnlyList<string> args, Assembly hostAssembly, IReadOnlyList<IModule> modules, IReadOnlyList<string> furtherSecrets, Action<HostApplicationBuilder>? configure)
    {
        var builder = Microsoft.Extensions.Hosting.Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = [.. args.Skip(1)], ContentRootPath = AppContext.BaseDirectory });
        configure?.Invoke(builder);
        builder.AddErpPlatform(hostAssembly, modules, KeyVaultReferencesOf(furtherSecrets));
        builder.Services.TryAddSingleton<RetentionRunner>();
        builder.Services.AddOptions<MigratorDatabaseOptions>().BindConfiguration(MigratorDatabaseOptions.SectionName);
        builder.Services.AddSingleton<IPostConfigureOptions<DatabaseOptions>, MigratorConnectionStringSetup>();

        return builder.Build();
    }

    private static ILogger LoggerOf(IHost host) => host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(MigratorApplication).FullName!);

    private static async Task<int> MigrateAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
    {
        await services.GetRequiredService<DatabaseMigrator>().MigrateAllAsync(cancellationToken).ConfigureAwait(false);
        var seeding = services.GetRequiredService<SeedRunner>();
        await seeding.RunAsync(cancellationToken).ConfigureAwait(false);
        var retention = await services.GetRequiredService<RetentionRunner>().RunAsync(cancellationToken).ConfigureAwait(false);
        LogMigrated(logger, seeding.Seeders.Count, retention.Completed, retention.Failed);

        return MigratorExitCodes.Succeeded;
    }

    private static async Task<int> RetainAsync(IServiceProvider services, ILogger logger, CancellationToken cancellationToken)
    {
        var retention = await services.GetRequiredService<RetentionRunner>().RunAsync(cancellationToken).ConfigureAwait(false);
        LogRetained(logger, retention.Completed, retention.Failed);

        return retention.Failed == 0 ? MigratorExitCodes.Succeeded : MigratorExitCodes.Failed;
    }

    private static int ReportStatus(IReadOnlyList<MigrationStatus> status, ILogger logger)
    {
        foreach (var schema in status)
        {
            LogSchemaStatus(logger, schema.Schema, schema.Pending.Count, schema.Pending);
        }

        return status.Any(schema => schema.Pending.Count > 0) ? MigratorExitCodes.MigrationsPending : MigratorExitCodes.Succeeded;
    }

    private static void ReportDatabaseAhead(IReadOnlyList<MigrationStatus> ahead, string command, ILogger logger)
    {
        foreach (var schema in ahead)
        {
            LogUnknownMigrations(logger, schema.Schema, schema.Unknown.Count, schema.Unknown);
        }

        LogDatabaseAhead(logger, command);
    }

    private static string ExitCodeLine(int exitCode, string meaning) => string.Create(CultureInfo.InvariantCulture, $"  {exitCode,-4}{meaning}");

    [LoggerMessage(Level = LogLevel.Information, Message = "Every schema is migrated and {SeederCount} seeder(s) ran; {CompletedCount} retention sweep(s) completed and {FailedCount} failed.")]
    private static partial void LogMigrated(ILogger logger, int seederCount, int completedCount, int failedCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "{CompletedCount} retention sweep(s) completed and {FailedCount} failed.")]
    private static partial void LogRetained(ILogger logger, int completedCount, int failedCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Schema {Schema} has {PendingCount} pending migration(s): {Migrations}")]
    private static partial void LogSchemaStatus(ILogger logger, string schema, int pendingCount, IReadOnlyList<string> migrations);

    [LoggerMessage(Level = LogLevel.Error, Message = "Schema {Schema} holds {UnknownCount} migration(s) this release does not know: {Migrations}")]
    private static partial void LogUnknownMigrations(ILogger logger, string schema, int unknownCount, IReadOnlyList<string> migrations);

    [LoggerMessage(Level = LogLevel.Error, Message = "The database is ahead of this release, so the {Command} command did not run.")]
    private static partial void LogDatabaseAhead(ILogger logger, string command);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The migrator was cancelled before it finished.")]
    private static partial void LogCancelled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "The migrator failed.")]
    private static partial void LogFailed(ILogger logger, Exception exception);
}
