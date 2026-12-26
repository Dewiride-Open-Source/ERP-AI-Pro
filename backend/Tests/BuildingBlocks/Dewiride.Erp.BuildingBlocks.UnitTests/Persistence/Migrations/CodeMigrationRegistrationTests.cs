using Dewiride.Erp.BuildingBlocks.Persistence.Migrations;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Persistence.Migrations;

public sealed class CodeMigrationRegistrationTests
{
    [Theory]
    [InlineData("20261226093000_TidyNames")]
    [InlineData("20261226093000_t2")]
    public void Constructor_TimestampAndName_KeepsTheId(string id) => Assert.Equal(id, Register(id).Id);

    [Fact]
    public void Constructor_IdOfTheGreatestLength_KeepsIt()
    {
        var id = "20261226093000_".PadRight(CodeMigrationRegistration.IdMaxLength, 'a');

        Assert.Equal(id, Register(id).Id);
    }

    [Theory]
    [InlineData("TidyNames")]
    [InlineData("20261226_TidyNames")]
    [InlineData("20261226093000TidyNames")]
    [InlineData("20261226093000_")]
    [InlineData("20261226093000_2Names")]
    [InlineData("20261226093000_Tidy-Names")]
    [InlineData("20261226093000_TidyNames\n")]
    public void Constructor_OtherId_ThrowsNamingIt(string id)
    {
        var failure = Assert.Throws<ArgumentException>(() => Register(id));

        Assert.Contains(id, failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Constructor_IdLongerThanTheHistoryHolds_Throws() =>
        Assert.Throws<ArgumentException>(() => Register("20261226093000_".PadRight(CodeMigrationRegistration.IdMaxLength + 1, 'a')));

    private static CodeMigrationRegistration Register(string id) => new(typeof(ICodeMigration), id, "test_sample");
}
