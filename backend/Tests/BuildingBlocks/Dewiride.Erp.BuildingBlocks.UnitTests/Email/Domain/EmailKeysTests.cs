using Dewiride.Erp.BuildingBlocks.Email.Domain;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Domain;

public sealed class EmailKeysTests
{
    [Theory]
    [InlineData("0198f6a2-7c1e-7b3a-9d4e-2f6a8b1c3d5e")]
    [InlineData("2026-12-24:0198f6a2-7c1e-7b3a-9d4e-2f6a8b1c3d5e")]
    [InlineData("a")]
    [InlineData("A.b_c:d+e-9")]
    public void IsWellFormed_IdsAndDates_Accepts(string key)
    {
        Assert.True(EmailKeys.IsWellFormed(key));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("invoice 7")]
    [InlineData("asha@example.com")]
    [InlineData("invoice/7")]
    [InlineData("invoice-7\n")]
    [InlineData("चालान-7")]
    public void IsWellFormed_AnythingElse_Refuses(string? key)
    {
        Assert.False(EmailKeys.IsWellFormed(key));
    }

    [Fact]
    public void IsWellFormed_LongestKey_IsAcceptedAndOneCharacterMoreIsNot()
    {
        Assert.True(EmailKeys.IsWellFormed(new string('a', EmailKeys.MaxLength)));
        Assert.False(EmailKeys.IsWellFormed(new string('a', EmailKeys.MaxLength + 1)));
    }
}
