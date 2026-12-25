using System.Text;
using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample;
using Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Sample.Payees;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Testing.Encryption;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.IntegrationTests.Persistence.Protection;

public sealed class ProtectedPropertyStorageTests(SampleDatabase database) : IClassFixture<SampleDatabase>
{
    private const string Pan = "ABCPE1234F";

    private const string AccountNumber = "50100123456789";

    private const string OtherAccountNumber = "919010012345678";

    [Fact]
    public async Task SaveChangesAsync_ProtectedValues_AreInNeitherTheRowNorItsChangeRecords()
    {
        var id = await AddAsync(Pan, AccountNumber);
        await ChangeAsync(id, payee => payee.PayInto(OtherAccountNumber));
        await ChangeAsync(id, payee => payee.PayInto(null));
        await ChangeAsync(id, payee => payee.PayInto(AccountNumber));

        var row = await StoredAsync(id);
        var records = await database.ChangeRecordsOfAsync(id.Value);

        Assert.NotNull(row.Pan);
        Assert.NotNull(row.AccountNumber);
        Assert.Equal([ChangeOperation.Created, ChangeOperation.Updated, ChangeOperation.Updated, ChangeOperation.Updated], records.Select(record => record.Operation));
        foreach (var value in new[] { Pan, AccountNumber, OtherAccountNumber })
        {
            Assert.All([row.Pan, row.AccountNumber], stored => Assert.False(Holds(stored, value)));
            Assert.All(records, record => Assert.DoesNotContain(value, record.Changes, StringComparison.Ordinal));
        }

        Assert.Contains("\"kind\":\"withheld\"", records[1].Changes!.Replace(" ", string.Empty, StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Query_ProtectedValues_AreReadWholeAndMayBeAskedForTheirAbsence()
    {
        var name = Guid.CreateVersion7().ToString("N");
        var full = await AddAsync(Pan, AccountNumber, name);
        var empty = await AddAsync(null, null, name);
        await using var context = database.CreateContext();

        var stored = await context.Payees.AsNoTracking().SingleAsync(p => p.Id == full, TestContext.Current.CancellationToken);
        var projected = await context.Payees.Where(p => p.Name == name).OrderBy(p => p.Id).Select(p => new { p.Id, p.Pan }).ToDictionaryAsync(p => p.Id, p => p.Pan, TestContext.Current.CancellationToken);
        var chosen = await context.Payees.Where(p => p.Name == name).Select(p => new { p.Id, Pan = p.Id == full ? p.Pan : null }).ToDictionaryAsync(p => p.Id, p => p.Pan, TestContext.Current.CancellationToken);
        var listed = await context.Payees.Where(p => p.Id == full).Select(p => new[] { p.Name, p.Pan }).SingleAsync(TestContext.Current.CancellationToken);
        var without = await context.Payees.Where(p => p.Name == name && p.AccountNumber == null).Select(p => p.Id).ToListAsync(TestContext.Current.CancellationToken);

        Assert.Equal(Pan, stored.Pan);
        Assert.Equal(AccountNumber, stored.AccountNumber);
        Assert.Equal(Pan, projected[full]);
        Assert.Null(projected[empty]);
        Assert.Equal(Pan, chosen[full]);
        Assert.Null(chosen[empty]);
        Assert.Equal([name, Pan], listed);
        Assert.Equal([empty], without);
    }

    [Fact]
    public async Task Query_ComparingAProtectedValueInAModuleContext_IsRefused()
    {
        await using var scope = database.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SampleDbContext>();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => context.Payees.AnyAsync(p => p.Pan == Pan, TestContext.Current.CancellationToken));

        Assert.StartsWith("SamplePayee.Pan is protected", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Query_ValueMovedToAnotherColumn_DoesNotOpen()
    {
        var id = await AddAsync(Pan, AccountNumber);
        await using var context = database.CreateContext();
        await context.Database.ExecuteSqlAsync($"UPDATE [test_sample].[SamplePayees] SET [AccountNumber] = [Pan] WHERE [Id] = {id.Value}", TestContext.Current.CancellationToken);

        var exception = await Assert.ThrowsAsync<FieldProtectionException>(() => context.Payees.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));

        Assert.DoesNotContain(Pan, exception.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SaveChangesAsync_AfterARotation_OpensOldValuesAndProtectsNewOnesWithTheNewKey()
    {
        var former = TestFieldProtection.NewKey("former");
        var rotated = TestFieldProtection.CreateProtector(TestFieldProtection.NewKey("current"), former);
        var id = SamplePayeeId.Create();
        await using (var before = database.CreateContext(TestFieldProtection.CreateProtector(former)))
        {
            before.Payees.Add(new SamplePayee(id, "Rotated", Pan, AccountNumber));
            await before.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using (var after = database.CreateContext(rotated))
        {
            var payee = await after.Payees.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken);
            Assert.Equal(AccountNumber, payee.AccountNumber);
            payee.PayInto(OtherAccountNumber);
            await after.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var again = database.CreateContext(rotated);
        var stored = await again.Payees.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken);
        Assert.Equal(Pan, stored.Pan);
        Assert.Equal(OtherAccountNumber, stored.AccountNumber);
        var row = await StoredAsync(id);
        Assert.True(Holds(row.Pan!, "former"));
        Assert.True(Holds(row.AccountNumber!, "current"));
    }

    private async Task<SamplePayeeId> AddAsync(string? pan, string? accountNumber, string name = "Payee")
    {
        var id = SamplePayeeId.Create();
        await using var context = database.CreateContext();
        context.Payees.Add(new SamplePayee(id, name, pan, accountNumber));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return id;
    }

    private async Task ChangeAsync(SamplePayeeId id, Action<SamplePayee> change)
    {
        database.Clock.Advance(TimeSpan.FromMinutes(1));
        await using var context = database.CreateContext();
        change(await context.Payees.SingleAsync(p => p.Id == id, TestContext.Current.CancellationToken));
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private async Task<StoredPayee> StoredAsync(SamplePayeeId id)
    {
        await using var context = database.CreateContext();

        return await context.Database
            .SqlQuery<StoredPayee>($"SELECT [Pan], [AccountNumber] FROM [test_sample].[SamplePayees] WHERE [Id] = {id.Value}")
            .SingleAsync(TestContext.Current.CancellationToken);
    }

    private static bool Holds(byte[] stored, string text) =>
        stored.AsSpan().IndexOf(Encoding.UTF8.GetBytes(text)) >= 0 || stored.AsSpan().IndexOf(Encoding.Unicode.GetBytes(text)) >= 0;

    private sealed record StoredPayee(byte[]? Pan, byte[]? AccountNumber);
}
