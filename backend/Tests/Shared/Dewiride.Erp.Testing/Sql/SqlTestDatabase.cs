using System.Data;
using System.Security.Cryptography;
using Dewiride.Erp.BuildingBlocks.Modules;
using Microsoft.Data.SqlClient;
using Xunit;
using HostModules = Dewiride.Erp.Host.Composition.Modules;

namespace Dewiride.Erp.Testing.Sql;

// The database of one test process, holding the schemas of a module list: the Community's, or the list a derived fixture hands
// over, which a test project of modules kept elsewhere declares in place of this one.
public class SqlTestDatabase : IAsyncLifetime
{
    public const string ConnectionVariable = "ERP_TEST_SQL_CONNECTION";

    public const string NamePrefix = "ErpAiProTest_";

    private const string LeftoverLockSuffix = "leftovers";

    private const string CreateStatement = "DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name) + N';'; EXEC sp_executesql @sql;";

    private const string DropStatement =
        "IF DB_ID(@name) IS NOT NULL BEGIN DECLARE @sql nvarchar(max) = N'ALTER DATABASE ' + QUOTENAME(@name) + N' SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE ' + QUOTENAME(@name) + N';'; EXEC sp_executesql @sql; END";

    private static readonly TimeSpan TestProcessLeftoverAge = TimeSpan.FromHours(24);

    private static SqlTestDatabase? _current;

    private readonly IReadOnlyList<IModule> _modules;

    private readonly string _namePrefix;

    private readonly TimeSpan _leftoverAge;

    private string? _serverConnectionString;

    private SqlConnection? _presence;

    public SqlTestDatabase()
        : this(HostModules.All)
    {
    }

    protected SqlTestDatabase(IReadOnlyList<IModule> modules)
        : this(modules, NamePrefix, TestProcessLeftoverAge)
    {
    }

    private SqlTestDatabase(IReadOnlyList<IModule> modules, string namePrefix, TimeSpan leftoverAge)
    {
        _modules = modules;
        _namePrefix = namePrefix;
        _leftoverAge = leftoverAge;
    }

    public static SqlTestDatabase Current =>
        _current ?? throw new InvalidOperationException(
            "No test database exists. Declare [assembly: AssemblyFixture(typeof(SqlTestDatabase))] in the test project (docs/guides/testing.md) or pass a connection string with ErpApiFactory.WithConfiguration.");

    public static bool Exists => _current is not null;

    public string Name { get; private set; } = string.Empty;

    public string ConnectionString { get; private set; } = string.Empty;

    public static SqlTestDatabase WithNamePrefix(IReadOnlyList<IModule> modules, string namePrefix, TimeSpan leftoverAge)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentException.ThrowIfNullOrWhiteSpace(namePrefix);
        ArgumentOutOfRangeException.ThrowIfLessThan(leftoverAge, TimeSpan.FromMinutes(1));

        return new SqlTestDatabase(modules, namePrefix, leftoverAge);
    }

    public static string ResolveServerConnectionString(Func<string, string?> environmentVariable)
    {
        ArgumentNullException.ThrowIfNull(environmentVariable);

        var server = environmentVariable(ConnectionVariable);
        if (string.IsNullOrWhiteSpace(server))
        {
            throw new InvalidOperationException(
                $"{ConnectionVariable} is not set. Point it at a SQL Server whose login may create databases, for example " +
                "Server=localhost;Integrated Security=True;Encrypt=True;TrustServerCertificate=True (docs/guides/testing.md).");
        }

        var builder = new SqlConnectionStringBuilder(server);
        if (!string.IsNullOrEmpty(builder.InitialCatalog))
        {
            throw new InvalidOperationException(
                $"{ConnectionVariable} must not name a database ('{builder.InitialCatalog}' was given); the fixture creates one per test process.");
        }

        return builder.ConnectionString;
    }

    public async ValueTask InitializeAsync()
    {
        _serverConnectionString = ResolveServerConnectionString(Environment.GetEnvironmentVariable);
        Name = NewName(_namePrefix);

        _presence = new SqlConnection(new SqlConnectionStringBuilder(_serverConnectionString) { Pooling = false }.ConnectionString);
        await _presence.OpenAsync();
        await HoldPresenceAsync(_presence, Name);
        await using (var connection = new SqlConnection(_serverConnectionString))
        {
            await connection.OpenAsync();
            await DropLeftoversAsync(connection);
            await CreateAsync(connection, Name);
        }

        ConnectionString = new SqlConnectionStringBuilder(_serverConnectionString) { InitialCatalog = Name }.ConnectionString;
        await TestDatabaseHost.MigrateAsync(ConnectionString, _modules);
        _current = this;
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);
        if (_serverConnectionString is null)
        {
            return;
        }

        _current = null;
        SqlConnection.ClearAllPools();
        await using (var connection = new SqlConnection(_serverConnectionString))
        {
            await connection.OpenAsync();
            await DropAsync(connection, Name);
        }

        if (_presence is not null)
        {
            await _presence.DisposeAsync();
        }
    }

    internal static string NewName() => NewName(NamePrefix);

    internal static Task CreateAsync(SqlConnection connection, string database) => ExecuteAsync(connection, CreateStatement, database);

    internal static Task DropAsync(SqlConnection connection, string database) => ExecuteAsync(connection, DropStatement, database);

    private static string NewName(string namePrefix) => $"{namePrefix}{TimeProvider.System.GetUtcNow():yyyyMMddHHmmss}_{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(4))}";

    private static async Task HoldPresenceAsync(SqlConnection connection, string database)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = "sp_getapplock";
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@Resource", database);
        command.Parameters.AddWithValue("@LockMode", "Exclusive");
        command.Parameters.AddWithValue("@LockOwner", "Session");
        command.Parameters.AddWithValue("@LockTimeout", 0);
        var outcome = command.Parameters.Add("@Result", SqlDbType.Int);
        outcome.Direction = ParameterDirection.ReturnValue;
        await command.ExecuteNonQueryAsync();
        if ((int)outcome.Value < 0)
        {
            throw new InvalidOperationException($"The lock '{database}' that marks the test database as in use was not granted (sp_getapplock returned {outcome.Value}).");
        }
    }

    private async Task DropLeftoversAsync(SqlConnection connection)
    {
        var lockResource = _namePrefix + LeftoverLockSuffix;
        await using var command = connection.CreateCommand();
        command.CommandText = "sp_getapplock";
        command.CommandType = CommandType.StoredProcedure;
        command.Parameters.AddWithValue("@Resource", lockResource);
        command.Parameters.AddWithValue("@LockMode", "Exclusive");
        command.Parameters.AddWithValue("@LockOwner", "Session");
        command.Parameters.AddWithValue("@LockTimeout", (int)TimeSpan.FromMinutes(2).TotalMilliseconds);
        var outcome = command.Parameters.Add("@Result", SqlDbType.Int);
        outcome.Direction = ParameterDirection.ReturnValue;
        await command.ExecuteNonQueryAsync();
        if ((int)outcome.Value < 0)
        {
            throw new InvalidOperationException($"The lock '{lockResource}' guarding the cleanup of leftover test databases was not granted (sp_getapplock returned {outcome.Value}).");
        }

        foreach (var leftover in await FindLeftoversAsync(connection))
        {
            await DropAsync(connection, leftover);
        }

        await using var release = connection.CreateCommand();
        release.CommandText = "sp_releaseapplock";
        release.CommandType = CommandType.StoredProcedure;
        release.Parameters.AddWithValue("@Resource", lockResource);
        release.Parameters.AddWithValue("@LockOwner", "Session");
        await release.ExecuteNonQueryAsync();
    }

    private async Task<List<string>> FindLeftoversAsync(SqlConnection connection)
    {
        var leftovers = new List<string>();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT name FROM sys.databases WHERE name LIKE @pattern AND create_date < DATEADD(minute, -@minutes, GETDATE()) AND APPLOCK_TEST('public', name, 'Exclusive', 'Session') = 1;";
        command.Parameters.AddWithValue("@pattern", _namePrefix.Replace("_", "[_]", StringComparison.Ordinal) + "%");
        command.Parameters.AddWithValue("@minutes", (int)_leftoverAge.TotalMinutes);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            leftovers.Add(reader.GetString(0));
        }

        return leftovers;
    }

    private static async Task ExecuteAsync(SqlConnection connection, string statement, string database)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = statement;
        command.Parameters.Add("@name", SqlDbType.NVarChar, 128).Value = database;
        await command.ExecuteNonQueryAsync();
    }
}
