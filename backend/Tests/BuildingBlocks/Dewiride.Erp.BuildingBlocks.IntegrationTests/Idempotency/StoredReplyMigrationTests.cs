using Dewiride.Erp.BuildingBlocks.Idempotency.Persistence;
using Dewiride.Erp.Testing.Sql;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Idempotency;

public sealed class StoredReplyMigrationTests
{
    private const string BeforeProtection = "20260922104853_InitialIdempotencyKeys";

    [Fact]
    public async Task Migrate_RepliesStoredBeforeTheyWereProtected_AreDeletedInBothDirections()
    {
        await using var database = await EmptyTestDatabase.CreateAsync();
        using var host = TestDatabaseHost.Build(database.ConnectionString);
        await using var scope = host.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<IdempotencyDbContext>();
        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(BeforeProtection, TestContext.Current.CancellationToken);
        await InsertAsync(context);

        await migrator.MigrateAsync(cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(0, await CountAsync(context));
        await InsertAsync(context);

        await migrator.MigrateAsync(BeforeProtection, TestContext.Current.CancellationToken);

        Assert.Equal(0, await CountAsync(context));
    }

    private static async Task InsertAsync(IdempotencyDbContext context)
    {
        var now = TimeProvider.System.GetUtcNow();
        await context.Database.ExecuteSqlAsync(
            $"INSERT INTO [platform_idempotency].[IdempotencyKeys] ([ActorId], [Key], [Fingerprint], [Status], [CreatedAt], [ExpiresAt]) VALUES ({Guid.CreateVersion7()}, {Guid.CreateVersion7()}, {new byte[32]}, CAST(1 AS tinyint), {now}, {now.AddDays(1)})",
            TestContext.Current.CancellationToken);

        Assert.Equal(1, await CountAsync(context));
    }

    private static Task<int> CountAsync(IdempotencyDbContext context) =>
        context.Database.SqlQuery<int>($"SELECT COUNT(*) AS [Value] FROM [platform_idempotency].[IdempotencyKeys]").SingleAsync(TestContext.Current.CancellationToken);
}
