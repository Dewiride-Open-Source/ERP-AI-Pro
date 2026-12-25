using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Clients.Domain;

public sealed class ClientProfileTests
{
    [Fact]
    public void From_RegisteredClient_KeepsItsNumbersInOneFormAndItsPlaceInIndia()
    {
        var entry = ClientEntries.Registered with { Gstin = " 08-abcde 1234f1z5 ", Tan = "jdhm 12345 a", PostalCode = "342 001" };

        var profile = ClientProfile.From(entry).Value;

        Assert.Equal(RecipientKind.Registered, profile.Kind);
        Assert.Equal(ClientEntries.Gstin, profile.Gstin);
        Assert.Equal("JDHM12345A", profile.Tan);
        Assert.Equal(("08", "342001", "IN"), (profile.StateCode, profile.PostalCode, profile.CountryCode));
        Assert.Equal("+919876543210", profile.PhoneNumber);
        Assert.Equal(Currency.Inr, profile.Currency);
        Assert.Equal(30, profile.PaymentDays);
    }

    [Fact]
    public void From_ClientWithAGstinAndNoStateCountryOrCurrency_TakesThemFromTheGstin()
    {
        var entry = ClientEntries.SpecialEconomicZone with { StateCode = " ", CountryCode = null, Currency = null };

        var profile = ClientProfile.From(entry).Value;

        Assert.Equal(("08", "IN", Currency.Inr), (profile.StateCode, profile.CountryCode, profile.Currency));
    }

    [Fact]
    public void From_ClientInIndiaWithoutAGstin_KeepsTheStateItNames()
    {
        var profile = ClientProfile.From(ClientEntries.Unregistered with { StateCode = "27", PostalCode = "400001" }).Value;

        Assert.Null(profile.Gstin);
        Assert.Equal("27", profile.StateCode);
    }

    [Fact]
    public void From_ClientOutsideIndia_KeepsItsCountryAndCurrencyInCapitals()
    {
        var entry = ClientEntries.Overseas with { CountryCode = "gb", Currency = "gbp", PostalCode = " sw1a  1aa " };

        var profile = ClientProfile.From(entry).Value;

        Assert.Equal((null, "SW1A 1AA", "GB"), (profile.StateCode, profile.PostalCode, profile.CountryCode));
        Assert.Equal("GBP", profile.Currency.Code);
    }

    [Fact]
    public void From_ClientOutsideIndiaWithoutAPostalCode_HasNone()
    {
        Assert.Null(ClientProfile.From(ClientEntries.Overseas with { PostalCode = " " }).Value.PostalCode);
    }

    [Fact]
    public void From_TextWithLineBreaksTabsAndRunsOfSpaces_KeepsOneSpaceBetweenWords()
    {
        var entry = ClientEntries.Registered with { LegalName = "  Marwar\r\nTextiles\t Private  Limited ", AddressLine1 = "12\u00a0Station  Road", City = " Jodhpur " };

        var profile = ClientProfile.From(entry).Value;

        Assert.Equal("Marwar Textiles Private Limited", profile.LegalName);
        Assert.Equal("12 Station Road", profile.AddressLine1);
        Assert.Equal("Jodhpur", profile.City);
    }

    [Fact]
    public void From_BlankOptionalFields_AreLeftOut()
    {
        var entry = ClientEntries.Registered with { TradeName = " ", AddressLine2 = "", InvoiceEmail = "\t", PhoneNumber = " ", Tan = " " };

        var profile = ClientProfile.From(entry).Value;

        Assert.Null(profile.TradeName);
        Assert.Null(profile.AddressLine2);
        Assert.Null(profile.InvoiceEmail);
        Assert.Null(profile.PhoneNumber);
        Assert.Null(profile.Tan);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(ClientProfile.MaxPaymentDays)]
    public void From_PaymentDaysAtTheLimits_AreKept(int days)
    {
        Assert.Equal(days, ClientProfile.From(ClientEntries.Registered with { PaymentDays = days }).Value.PaymentDays);
    }

    [Fact]
    public void From_NamesAndAddressOfTheLimit_AreKept()
    {
        var name = new string('a', ClientProfile.NameMaxLength);
        var line = new string('b', ClientProfile.AddressLineMaxLength);
        var city = new string('c', ClientProfile.CityMaxLength);

        var profile = ClientProfile.From(ClientEntries.Registered with { LegalName = $" {name} ", TradeName = name, AddressLine1 = line, AddressLine2 = line, City = city }).Value;

        Assert.Equal((name, name, line, line, city), (profile.LegalName, profile.TradeName, profile.AddressLine1, profile.AddressLine2, profile.City));
    }

    public static TheoryData<string, string> Refusals => new()
    {
        { "client.gstin-required", nameof(Client.Gstin) },
        { "client.gstin-invalid", nameof(Client.Gstin) },
        { "client.gstin-not-of-kind", nameof(Client.Gstin) },
        { "client.legal-name-required", nameof(Client.LegalName) },
        { "client.legal-name-too-long", nameof(Client.LegalName) },
        { "client.trade-name-too-long", nameof(Client.TradeName) },
        { "client.address-line1-required", nameof(Client.AddressLine1) },
        { "client.address-line1-too-long", nameof(Client.AddressLine1) },
        { "client.address-line2-too-long", nameof(Client.AddressLine2) },
        { "client.city-required", nameof(Client.City) },
        { "client.city-too-long", nameof(Client.City) },
        { "client.state-required", nameof(Client.StateCode) },
        { "client.state-unknown", nameof(Client.StateCode) },
        { "client.state-not-of-gstin", nameof(Client.StateCode) },
        { "client.state-not-of-kind", nameof(Client.StateCode) },
        { "client.pin-code-required", nameof(Client.PostalCode) },
        { "client.pin-code-invalid", nameof(Client.PostalCode) },
        { "client.postal-code-invalid", nameof(Client.PostalCode) },
        { "client.country-required", nameof(Client.CountryCode) },
        { "client.country-unknown", nameof(Client.CountryCode) },
        { "client.country-not-india", nameof(Client.CountryCode) },
        { "client.country-not-abroad", nameof(Client.CountryCode) },
        { "client.invoice-email-invalid", nameof(Client.InvoiceEmail) },
        { "client.phone-number-invalid", nameof(Client.PhoneNumber) },
        { "client.currency-required", nameof(Client.Currency) },
        { "client.currency-unknown", nameof(Client.Currency) },
        { "client.currency-not-rupees", nameof(Client.Currency) },
        { "client.payment-days-out-of-range", nameof(Client.PaymentDays) },
        { "client.tan-invalid", nameof(Client.Tan) },
        { "client.tan-not-of-kind", nameof(Client.Tan) },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public void From_EntryThatBreaksARule_IsRefusedKeyedByItsMember(string code, string member)
    {
        foreach (var entry in EntriesRefusedWith(code))
        {
            var refused = ClientProfile.From(entry);

            Assert.True(refused.IsFailure, $"{entry} was accepted.");
            Assert.Equal(code, refused.Error!.Code);
            Assert.Equal(member, Assert.Single(refused.Error.Fields.Keys));
        }
    }

    private static ClientEntry[] EntriesRefusedWith(string code)
    {
        var tooLong = new string('a', 101);

        return code switch
        {
            "client.gstin-required" => [ClientEntries.Registered with { Gstin = null }, ClientEntries.SpecialEconomicZone with { Gstin = "  " }],
            "client.gstin-invalid" => [ClientEntries.Registered with { Gstin = "08ABCDE1234F1Z" }, ClientEntries.SpecialEconomicZone with { Gstin = "ABABCDE1234F1Z5" }],
            "client.gstin-not-of-kind" => [ClientEntries.Unregistered with { Gstin = ClientEntries.Gstin }, ClientEntries.Overseas with { Gstin = ClientEntries.Gstin }],
            "client.legal-name-required" => [ClientEntries.Registered with { LegalName = null }, ClientEntries.Registered with { LegalName = " \r\n " }],
            "client.legal-name-too-long" => [ClientEntries.Registered with { LegalName = tooLong }],
            "client.trade-name-too-long" => [ClientEntries.Registered with { TradeName = tooLong }],
            "client.address-line1-required" => [ClientEntries.Registered with { AddressLine1 = "" }],
            "client.address-line1-too-long" => [ClientEntries.Registered with { AddressLine1 = tooLong }],
            "client.address-line2-too-long" => [ClientEntries.Registered with { AddressLine2 = tooLong }],
            "client.city-required" => [ClientEntries.Overseas with { City = " " }],
            "client.city-too-long" => [ClientEntries.Overseas with { City = tooLong }],
            "client.state-required" => [ClientEntries.Unregistered with { StateCode = null }],
            "client.state-unknown" => [ClientEntries.Unregistered with { StateCode = "RJ" }, ClientEntries.Unregistered with { StateCode = "8" }],
            "client.state-not-of-gstin" => [ClientEntries.Registered with { StateCode = "27" }],
            "client.state-not-of-kind" => [ClientEntries.Overseas with { StateCode = "08" }],
            "client.pin-code-required" => [ClientEntries.Registered with { PostalCode = null }, ClientEntries.Unregistered with { PostalCode = " " }],
            "client.pin-code-invalid" => [ClientEntries.Registered with { PostalCode = "34200" }, ClientEntries.Registered with { PostalCode = "042001" }, ClientEntries.Registered with { PostalCode = "34200A" }],
            "client.postal-code-invalid" => [ClientEntries.Overseas with { PostalCode = "98101_0100" }, ClientEntries.Overseas with { PostalCode = "12345678901234567" }],
            "client.country-required" => [ClientEntries.Overseas with { CountryCode = null }],
            "client.country-unknown" => [ClientEntries.Overseas with { CountryCode = "U1" }, ClientEntries.Overseas with { CountryCode = "USA" }],
            "client.country-not-india" => [ClientEntries.Registered with { CountryCode = "US" }, ClientEntries.Unregistered with { CountryCode = "NP" }],
            "client.country-not-abroad" => [ClientEntries.Overseas with { CountryCode = "in" }],
            "client.invoice-email-invalid" => [ClientEntries.Registered with { InvoiceEmail = "accounts" }, ClientEntries.Overseas with { InvoiceEmail = "a@example.com, b@example.com" }],
            "client.phone-number-invalid" => [ClientEntries.Registered with { PhoneNumber = "12345" }],
            "client.currency-required" => [ClientEntries.Overseas with { Currency = " " }],
            "client.currency-unknown" => [ClientEntries.Overseas with { Currency = "ABC" }],
            "client.currency-not-rupees" => [ClientEntries.Registered with { Currency = "USD" }, ClientEntries.Unregistered with { Currency = "EUR" }],
            "client.payment-days-out-of-range" => [ClientEntries.Registered with { PaymentDays = -1 }, ClientEntries.Registered with { PaymentDays = ClientProfile.MaxPaymentDays + 1 }],
            "client.tan-invalid" => [ClientEntries.Registered with { Tan = "JDHM1234A" }, ClientEntries.Unregistered with { Tan = "1234567890" }],
            "client.tan-not-of-kind" => [ClientEntries.Overseas with { Tan = "JDHM12345A" }],
            _ => throw new ArgumentOutOfRangeException(nameof(code), code, null),
        };
    }
}
