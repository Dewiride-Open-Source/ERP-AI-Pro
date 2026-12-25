using Dewiride.Erp.Extension.Host.Api;
using Dewiride.Erp.Host.Composition.Migrator;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Sql;
using Microsoft.Data.SqlClient;

namespace Dewiride.Erp.Extension.Modules.Samples.Notebook.IntegrationTests.Composition;

public sealed class ComposedMigratorTests
{
    [Fact]
    public async Task RunAsync_WithTheProgramsModuleList_MigratesTheCommunitysSchemasAndItsOwnModules()
    {
        await using var database = await EmptyTestDatabase.CreateAsync();

        Assert.Equal(MigratorExitCodes.MigrationsPending, await RunAsync(MigratorApplication.StatusCommand, database.ConnectionString));
        Assert.Equal(MigratorExitCodes.Succeeded, await RunAsync(MigratorApplication.MigrateCommand, database.ConnectionString));
        Assert.Equal(MigratorExitCodes.Succeeded, await RunAsync(MigratorApplication.StatusCommand, database.ConnectionString));

        Assert.Equal(1, await CountAsync(database.ConnectionString, "SELECT COUNT(*) FROM samples_notebook.__EFMigrationsHistory WHERE MigrationId LIKE '%[_]InitialNotebook'"));
        Assert.Equal(0, await CountAsync(database.ConnectionString, "SELECT COUNT(*) FROM samples_notebook.Notes"));
        Assert.Equal(0, await CountAsync(database.ConnectionString, "SELECT COUNT(*) FROM clients_core.Clients"));
    }

    private static Task<int> RunAsync(string command, string connectionString) =>
        MigratorApplication.RunAsync(
            [
                command,
                "--APPCONFIG_ENDPOINT=",
                $"--{ErpApiFactory.ConfigurationSourceSetting}={ErpApiFactory.InMemorySource}",
                $"--{ErpApiFactory.DatabaseConnectionKey}={connectionString}",
            ],
            typeof(ExtensionApi).Assembly,
            ExtensionApi.Modules);

    private static async Task<int> CountAsync(string connectionString, string query)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = query;

        return (int)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }
}
