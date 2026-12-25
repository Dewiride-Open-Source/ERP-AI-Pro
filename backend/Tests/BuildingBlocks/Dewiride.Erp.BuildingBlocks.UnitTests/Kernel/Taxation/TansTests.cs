using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Kernel.Taxation;

public sealed class TansTests
{
    [Theory]
    [InlineData("DELM12345L")]
    [InlineData("delm12345l")]
    [InlineData(" DEL M 12345 L ")]
    [InlineData("DELM-12345-L")]
    public void TryNormalise_FourLettersFiveDigitsAndALetter_KeepsThemInCapitalsWithoutSpacesOrHyphens(string text)
    {
        Assert.True(Tans.TryNormalise(text, out var tan));
        Assert.Equal("DELM12345L", tan);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("DELM12345")]
    [InlineData("DELM123456L")]
    [InlineData("DEL112345L")]
    [InlineData("DELM1234AL")]
    [InlineData("DELM123456")]
    [InlineData("DELM1234/L")]
    [InlineData("ABCDE1234F")]
    public void TryNormalise_AnythingElse_IsRefused(string? text)
    {
        Assert.False(Tans.TryNormalise(text, out var tan));
        Assert.Null(tan);
    }
}
