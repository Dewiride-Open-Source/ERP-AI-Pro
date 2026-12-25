using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Kernel.Taxation;

public sealed class GstinsTests
{
    [Theory]
    [InlineData("08 abcde-1234", "08ABCDE1234")]
    [InlineData("abcde\u00a01234f", "ABCDE1234F")]
    [InlineData(" - ", "")]
    [InlineData(null, "")]
    public void Tidy_PartOfAGstin_IsInCapitalsWithoutSpacesOrHyphens(string? text, string expected)
    {
        Assert.Equal(expected, Gstins.Tidy(text));
    }

    [Theory]
    [InlineData("08ABCDE1234F1Z5")]
    [InlineData("08abcde1234f1z5")]
    [InlineData(" 08 ABCDE 1234 F1Z5 ")]
    [InlineData("08-ABCDE1234F-1Z5")]
    public void TryNormalise_FifteenCharactersFromTheStateCode_KeepsThemInCapitalsWithoutSpacesOrHyphens(string text)
    {
        Assert.True(Gstins.TryNormalise(text, out var gstin));
        Assert.Equal("08ABCDE1234F1Z5", gstin);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("08ABCDE1234F1Z")]
    [InlineData("08ABCDE1234F1Z55")]
    [InlineData("A8ABCDE1234F1Z5")]
    [InlineData("0AABCDE1234F1Z5")]
    [InlineData("08ABCDE1234F1Z.")]
    [InlineData("०८ABCDE1234F1Z5")]
    public void TryNormalise_AnythingElse_IsRefused(string? text)
    {
        Assert.False(Gstins.TryNormalise(text, out var gstin));
        Assert.Null(gstin);
    }

    [Fact]
    public void StateCodeOf_Gstin_IsItsFirstTwoDigits()
    {
        Assert.Equal("08", Gstins.StateCodeOf("08ABCDE1234F1Z5"));
    }
}
