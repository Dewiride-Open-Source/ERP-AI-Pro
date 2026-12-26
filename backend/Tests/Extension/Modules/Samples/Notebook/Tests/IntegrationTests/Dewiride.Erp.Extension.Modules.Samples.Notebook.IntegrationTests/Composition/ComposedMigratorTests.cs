using Dewiride.Erp.Extension.Host.Api;
using Dewiride.Erp.Extension.Modules.Samples.Notebook.Notes.Persistence;
using Dewiride.Erp.Host.Composition.Migrator;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Encryption;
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

    [Fact]
    public async Task RunAsync_NotesSavedBeforeNamesWereTidied_TidiesThemOnceAndRecordsEachChange()
    {
        await using var database = await EmptyTestDatabase.CreateAsync();
        Assert.Equal(MigratorExitCodes.Succeeded, await RunAsync(MigratorApplication.MigrateCommand, database.ConnectionString));
        var full = "\u0958".PadRight(100, 'a');
        var untidied = await SaveNoteAsync(database.ConnectionString, "Cafe\u0301  de Flore ");
        var tidy = await SaveNoteAsync(database.ConnectionString, "First note");
        var growing = await SaveNoteAsync(database.ConnectionString, full);
        await RunSqlAsync(database.ConnectionString, $"DELETE FROM samples_notebook.__EFMigrationsHistory WHERE MigrationId = N'{TidyNoteNames.Id}'");
        Assert.Equal(MigratorExitCodes.MigrationsPending, await RunAsync(MigratorApplication.StatusCommand, database.ConnectionString));

        Assert.Equal(MigratorExitCodes.Succeeded, await RunAsync(MigratorApplication.MigrateCommand, database.ConnectionString));
        Assert.Equal(MigratorExitCodes.Succeeded, await RunAsync(MigratorApplication.MigrateCommand, database.ConnectionString));

        Assert.Equal(MigratorExitCodes.Succeeded, await RunAsync(MigratorApplication.StatusCommand, database.ConnectionString));
        Assert.Equal("Caf\u00e9 de Flore", await NameOfAsync(database.ConnectionString, untidied));
        Assert.Equal("First note", await NameOfAsync(database.ConnectionString, tidy));
        Assert.Equal(full, await NameOfAsync(database.ConnectionString, growing));
        Assert.Equal(1, await CountAsync(database.ConnectionString, "SELECT COUNT(*) FROM audit.ChangeRecords WHERE EntityType = 'samples.notebook.notes'"));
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
            ExtensionApi.Modules,
            [TestFieldProtection.EncryptionKeyKey]);

    private static async Task<Guid> SaveNoteAsync(string connectionString, string name)
    {
        var id = Guid.CreateVersion7();
        await RunSqlAsync(
            connectionString,
            "INSERT INTO samples_notebook.Notes (Id, Name, CreatedAt, CreatedBy) VALUES (@id, @name, SYSUTCDATETIME(), @id)",
            new SqlParameter("@id", id),
            new SqlParameter("@name", name));

        return id;
    }

    private static async Task<string> NameOfAsync(string connectionString, Guid id) =>
        (string)(await RunSqlAsync(connectionString, "SELECT Name FROM samples_notebook.Notes WHERE Id = @id", new SqlParameter("@id", id)))!;

    private static async Task<int> CountAsync(string connectionString, string query) => (int)(await RunSqlAsync(connectionString, query))!;

    private static async Task<object?> RunSqlAsync(string connectionString, string statement, params SqlParameter[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(TestContext.Current.CancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = statement;
        command.Parameters.AddRange(parameters);

        return await command.ExecuteScalarAsync(TestContext.Current.CancellationToken);
    }
}
