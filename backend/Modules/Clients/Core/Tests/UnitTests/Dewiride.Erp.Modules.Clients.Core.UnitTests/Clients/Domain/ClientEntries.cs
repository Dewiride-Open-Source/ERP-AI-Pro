using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Clients.Domain;

internal static class ClientEntries
{
    public const string Gstin = "08ABCDE1234F1Z5";

    public static ClientEntry Registered { get; } = new(
        RecipientKind.Registered,
        Gstin,
        LegalName: "Marwar Textiles Private Limited",
        TradeName: "Marwar Textiles",
        AddressLine1: "12 Station Road",
        AddressLine2: "Near the clock tower",
        City: "Jodhpur",
        StateCode: "08",
        PostalCode: "342001",
        CountryCode: "IN",
        InvoiceEmail: "accounts@example.com",
        PhoneNumber: "98765 43210",
        Currency: "INR",
        PaymentDays: 30,
        Tan: "JDHM12345A");

    public static ClientEntry SpecialEconomicZone { get; } = Registered with { Kind = RecipientKind.SpecialEconomicZone };

    public static ClientEntry Unregistered { get; } = Registered with { Kind = RecipientKind.Unregistered, Gstin = null, Tan = null };

    public static ClientEntry Overseas { get; } = new(
        RecipientKind.Overseas,
        Gstin: null,
        LegalName: "Lakeside Studio LLC",
        TradeName: null,
        AddressLine1: "500 Harbor Street",
        AddressLine2: null,
        City: "Seattle",
        StateCode: null,
        PostalCode: "98101",
        CountryCode: "US",
        InvoiceEmail: null,
        PhoneNumber: "+1 206 555 0100",
        Currency: "USD",
        PaymentDays: 45,
        Tan: null);
}
