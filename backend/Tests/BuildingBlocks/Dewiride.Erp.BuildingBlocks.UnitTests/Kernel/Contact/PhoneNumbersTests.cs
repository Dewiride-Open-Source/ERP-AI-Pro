using Dewiride.Erp.BuildingBlocks.Kernel.Contact;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Kernel.Contact;

public sealed class PhoneNumbersTests
{
    [Theory]
    [InlineData("98765 43210", "+919876543210")]
    [InlineData("098765-43210", "+919876543210")]
    [InlineData("  6123456789 ", "+916123456789")]
    [InlineData("+91 98765 43210", "+919876543210")]
    [InlineData("+44 (20) 7946 0958", "+442079460958")]
    [InlineData("+1 415 555 0132", "+14155550132")]
    [InlineData("+12345678", "+12345678")]
    [InlineData("+123456789012345", "+123456789012345")]
    public void TryNormalise_MobileOrInternationalNumber_ReadsItWhetherOrNotLandlinesAreRead(string text, string expected)
    {
        Assert.True(PhoneNumbers.TryNormalise(text, landlines: false, out var mobile));
        Assert.True(PhoneNumbers.TryNormalise(text, landlines: true, out var any));
        Assert.Equal(expected, mobile);
        Assert.Equal(expected, any);
    }

    [Theory]
    [InlineData("0141-2345678", "+911412345678")]
    [InlineData("(011) 2345 6789", "+911123456789")]
    [InlineData("5876543210", "+915876543210")]
    public void TryNormalise_IndianLandlineNumber_IsReadOnlyWithLandlines(string text, string expected)
    {
        Assert.True(PhoneNumbers.TryNormalise(text, landlines: true, out var number));
        Assert.Equal(expected, number);
        Assert.False(PhoneNumbers.TryNormalise(text, landlines: false, out var refused));
        Assert.Null(refused);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("+")]
    [InlineData("987654321")]
    [InlineData("98765432101")]
    [InlineData("0098765432")]
    [InlineData("+0 123 456 789")]
    [InlineData("+1234567")]
    [InlineData("+1234567890123456")]
    [InlineData("+91 98765+43210")]
    [InlineData("98765.43210")]
    [InlineData("phone 9876543210")]
    [InlineData("९८७६५४३२१०")]
    public void TryNormalise_TextThatIsNoPhoneNumber_IsRefused(string? text)
    {
        Assert.False(PhoneNumbers.TryNormalise(text, landlines: true, out var number));
        Assert.Null(number);
    }
}
