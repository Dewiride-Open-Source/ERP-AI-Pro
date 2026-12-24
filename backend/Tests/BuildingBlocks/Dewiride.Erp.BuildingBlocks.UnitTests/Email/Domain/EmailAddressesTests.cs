using Dewiride.Erp.BuildingBlocks.Email.Domain;

namespace Dewiride.Erp.BuildingBlocks.UnitTests.Email.Domain;

public sealed class EmailAddressesTests
{
    [Theory]
    [InlineData("asha@example.com")]
    [InlineData("Asha.Rao+erp@mail.example.co.in")]
    [InlineData("asha_rao-1@example.com")]
    [InlineData("o'brien@example.com")]
    [InlineData("आशा@उदाहरण.भारत")]
    public void IsWellFormed_OneMailboxAtADomain_Accepts(string address)
    {
        Assert.True(EmailAddresses.IsWellFormed(address));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("asha")]
    [InlineData("asha@")]
    [InlineData("@example.com")]
    [InlineData("asha@@example.com")]
    [InlineData(" asha@example.com")]
    [InlineData("asha@example.com ")]
    [InlineData("asha rao@example.com")]
    [InlineData("Asha Rao <asha@example.com>")]
    [InlineData("<asha@example.com>")]
    [InlineData("\"asha\"@example.com")]
    [InlineData("asha(work)@example.com")]
    [InlineData("asha@[192.0.2.1]")]
    [InlineData("asha@example.com,ravi@example.com")]
    [InlineData("asha@example.com;ravi@example.com")]
    [InlineData("asha@example.com\r\nBcc: ravi@example.com")]
    [InlineData("asha\0@example.com")]
    public void IsWellFormed_AnythingElse_Refuses(string? address)
    {
        Assert.False(EmailAddresses.IsWellFormed(address));
    }

    [Theory]
    [InlineData(EmailRecipient.AddressMaxLength, true)]
    [InlineData(EmailRecipient.AddressMaxLength + 1, false)]
    public void IsWellFormed_LongAddress_IsJudgedByItsLength(int length, bool expected)
    {
        const string domain = "@example.com";

        Assert.Equal(expected, EmailAddresses.IsWellFormed(new string('a', length - domain.Length) + domain));
    }
}
