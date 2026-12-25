using System.Text.Json;
using Dewiride.Erp.BuildingBlocks.Encryption.Fields;
using Dewiride.Erp.BuildingBlocks.Persistence;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes.Capture;
using Dewiride.Erp.BuildingBlocks.Persistence.Protection;
using Dewiride.Erp.BuildingBlocks.UnitTests.Encryption.Fields;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using static Dewiride.Erp.BuildingBlocks.UnitTests.Persistence.Protection.PayeeContext;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Persistence.Protection;

public sealed class ProtectedPropertyConventionsTests
{
    [Fact]
    public void Model_ProtectedProperty_IsStoredAsBytesOfItsLongestCiphertextUnderItsPurpose()
    {
        var protector = TestProtectors.Create();
        using var context = new PayeeContext(protector);

        var property = Pan(context);
        var stored = Assert.IsType<byte[]>(property.GetValueConverter()!.ConvertToProvider("ABCPE1234F"));

        Assert.Equal("varbinary(92)", property.GetColumnType());
        Assert.True(property.IsNullable);
        Assert.Equal("ABCPE1234F", protector.UnprotectText(stored, PanPurpose));
        Assert.Equal("ABCPE1234F", property.GetValueConverter()!.ConvertFromProvider(stored));
    }

    [Fact]
    public void Model_ContextsWithDifferentProtectors_NeverShareAModel()
    {
        var shared = TestProtectors.Create();
        using var first = new PayeeContext(shared);
        using var second = new PayeeContext(shared);
        using var other = new PayeeContext(TestProtectors.Create());

        Assert.Same(first.Model, second.Model);
        Assert.NotSame(first.Model, other.Model);
        var stored = Pan(other).GetValueConverter()!.ConvertToProvider("ABCPE1234F");
        Assert.Throws<FieldProtectionException>(() => Pan(first).GetValueConverter()!.ConvertFromProvider(stored));
    }

    [Fact]
    public void Model_WithoutAKey_IsBuiltAndFailsOnlyWhenAValueIsSaved()
    {
        using var context = new PayeeContext(TestProtectors.WithoutKey());

        var converter = Pan(context).GetValueConverter()!;

        Assert.Throws<InvalidOperationException>(() => converter.ConvertToProvider("ABCPE1234F"));
    }

    [Fact]
    public void Model_ContextWithoutAProtector_IsRefused()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => new PayeeContext(protector: null).Model);

        Assert.StartsWith("Payee.Pan is protected, so its context must pass the IFieldProtector", exception.Message, StringComparison.Ordinal);
    }

    public static TheoryData<string> Misuses => [.. MisuseConfigurations.Keys];

    private static Dictionary<string, Action<EntityTypeBuilder<Row>>> MisuseConfigurations { get; } = new(StringComparer.Ordinal)
    {
        ["is part of a key"] = row => row.HasAlternateKey(r => r.Text),
        ["an index"] = row => row.HasIndex(r => r.Text),
        ["a concurrency token"] = row => row.Property(r => r.Text).IsConcurrencyToken(),
        ["needs a maximum length"] = row => row.Property(r => r.Text).Metadata.SetMaxLength(null),
        ["is not a string"] = row => row.Property(r => r.Number).IsProtected("test.rows.rows.number"),
        ["belongs to a complex type"] = row => row.Property(r => r.Account.Number).HasMaxLength(34).IsProtected("test.rows.rows.account-number"),
        ["cannot filter"] = row => row.HasQueryFilter("Named", r => r.Text == "ABCPE1234F"),
        ["four lower-case kebab segments"] = row => row.Property(r => r.Text).IsProtected("test.rows.text"),
    };

    [Theory]
    [MemberData(nameof(Misuses))]
    public void Model_PropertyThatCannotBeProtected_IsRefusedWithTheReason(string reason)
    {
        var exception = Assert.ThrowsAny<Exception>(() => new RowContext(TestProtectors.Create(), MisuseConfigurations[reason]).Model);

        Assert.Contains(reason, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Model_PropertyMarkedAfterTheBaseCall_IsProtectedLikeTheOthers()
    {
        using var context = new RowContext(TestProtectors.Create(), _ => { });

        var property = context.Model.FindEntityType(typeof(Row))!.FindProperty(nameof(Row.Text))!;

        Assert.Equal("varbinary(92)", property.GetColumnType());
        Assert.IsType<byte[]>(property.GetValueConverter()!.ConvertToProvider("ABCPE1234F"));
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, "char(10)")]
    [InlineData(false, "binary(92)")]
    public void Model_ProtectedTextOfAFixedLength_IsStoredWithAVaryingOne(bool isFixedLength, string? columnType)
    {
        using var context = new RowContext(TestProtectors.Create(), row => row.Property(r => r.Text).IsFixedLength(isFixedLength).IsUnicode(false).HasColumnType(columnType));

        Assert.Equal("varbinary(92)", context.Model.FindEntityType(typeof(Row))!.FindProperty(nameof(Row.Text))!.GetColumnType());
    }

    [Fact]
    public void Model_QueryFilterAskingForTheAbsenceOfAProtectedValue_IsAccepted()
    {
        using var context = new RowContext(TestProtectors.Create(), row => row.HasQueryFilter("Named", r => r.Text != null));

        Assert.Single(context.Model.FindEntityType(typeof(Row))!.GetDeclaredQueryFilters());
    }

    [Theory]
    [InlineData("clients.core.clients.pan", true)]
    [InlineData("hr.core.bank-accounts.account-number", true)]
    [InlineData("clients.core.pan", false)]
    [InlineData("clients.core.clients.pan.value", false)]
    [InlineData("clients.core.clients.Pan", false)]
    [InlineData("clients.core.clients.pan\n", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsWellFormedPurpose_FourKebabSegments_IsTrue(string? purpose, bool wellFormed) =>
        Assert.Equal(wellFormed, ProtectedPropertyConventions.IsWellFormedPurpose(purpose));

    [Fact]
    public void Write_ProtectedProperty_SaysOnlyWhetherThereWasAValue()
    {
        using var context = new PayeeContext(TestProtectors.Create());
        var property = Assert.Single(RecordedEntityType.Of(context.Model.FindEntityType(typeof(Payee))!).Properties, p => p.Path == "pan");

        var written = ChangeValueWriter.Write([ChangedValue.Changed(property, null, "ABCPE1234F"), ChangedValue.Changed(property, "ABCPE1234F", "ABCPE1234G"), ChangedValue.Changed(property, "ABCPE1234G", null)])!;

        using var document = JsonDocument.Parse(written);
        var entries = document.RootElement.EnumerateArray().ToList();
        Assert.All(entries, entry => Assert.Equal("withheld", entry.GetProperty("kind").GetString()));
        Assert.Equal([null, "withheld", "withheld"], entries.Select(entry => entry.GetProperty("before").GetString()));
        Assert.Equal(["withheld", "withheld", null], entries.Select(entry => entry.GetProperty("after").GetString()));
        Assert.DoesNotContain("ABCPE", written, StringComparison.Ordinal);
    }

    private static IProperty Pan(PayeeContext context) => context.Model.FindEntityType(typeof(Payee))!.FindProperty(nameof(Payee.Pan))!;

    private sealed class RowContext(IFieldProtector protector, Action<EntityTypeBuilder<Row>> configure)
        : ModuleDbContext(new DbContextOptionsBuilder<RowContext>().UseSqlServer().Options, "test_rows", protector)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<Row>(row =>
            {
                row.ComplexProperty(r => r.Account);
                row.Property(r => r.Text).HasMaxLength(10).IsProtected("test.rows.rows.text");
                configure(row);
            });
        }
    }

    private sealed class Row
    {
        public Guid Id { get; set; }

        public string Text { get; set; } = string.Empty;

        public int Number { get; set; }

        public Account Account { get; set; } = new();
    }

    private sealed class Account
    {
        public string Number { get; set; } = string.Empty;
    }
}
