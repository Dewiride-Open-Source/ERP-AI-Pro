using Dewiride.Erp.Modules.Clients.Core.Taxes.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Taxes.Domain;

public sealed class PermanentAccountHolderTests
{
    [Theory]
    [InlineData("27AAAPA0000A1Z5", true)]
    [InlineData("27AAAHA0000A1Z5", true)]
    [InlineData("27AAACA0000A1Z5", false)]
    [InlineData("27AAAFA0000A1Z5", false)]
    [InlineData("27PPPCP0000P1ZP", false)]
    [InlineData("27AAAP", false)]
    public void IsIndividualOrFamily_FourthCharacterOfThePan_TellsAnIndividualOrAFamily(string gstin, bool expected)
    {
        Assert.Equal(expected, PermanentAccountHolder.IsIndividualOrFamily(gstin));
    }
}
