using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

internal static class ClientErrors
{
    public const string VersionMember = "Version";

    public static readonly Error GstinRequired = Field("client.gstin-required", nameof(Client.Gstin), "A registered business and a unit or developer of a Special Economic Zone have a GSTIN.");

    public static readonly Error GstinInvalid = Field("client.gstin-invalid", nameof(Client.Gstin), "A GSTIN has 15 characters: the two digits of its State code, then 13 letters or digits.");

    public static readonly Error GstinNotOfKind = Field("client.gstin-not-of-kind", nameof(Client.Gstin), "Only a registered business and a unit or developer of a Special Economic Zone have a GSTIN.");

    public static readonly Error GstinStateUnknown = Field("client.gstin-state-unknown", nameof(Client.Gstin), "The first two digits of the GSTIN are the GST code of no State or Union Territory today.");

    public static readonly Error LegalNameRequired = Field("client.legal-name-required", nameof(Client.LegalName), "The legal name of the client must not be empty.");

    public static readonly Error LegalNameTooLong = Field("client.legal-name-too-long", nameof(Client.LegalName), $"A legal name has at most {ClientProfile.NameMaxLength} characters.");

    public static readonly Error TradeNameTooLong = Field("client.trade-name-too-long", nameof(Client.TradeName), $"A trade name has at most {ClientProfile.NameMaxLength} characters.");

    public static readonly Error AddressLine1Required = Field("client.address-line1-required", nameof(Client.AddressLine1), "The first line of the address must not be empty.");

    public static readonly Error AddressLine1TooLong = Field("client.address-line1-too-long", nameof(Client.AddressLine1), $"A line of an address has at most {ClientProfile.AddressLineMaxLength} characters.");

    public static readonly Error AddressLine2TooLong = Field("client.address-line2-too-long", nameof(Client.AddressLine2), $"A line of an address has at most {ClientProfile.AddressLineMaxLength} characters.");

    public static readonly Error CityRequired = Field("client.city-required", nameof(Client.City), "The city must not be empty.");

    public static readonly Error CityTooLong = Field("client.city-too-long", nameof(Client.City), $"The city has at most {ClientProfile.CityMaxLength} characters.");

    public static readonly Error StateRequired = Field("client.state-required", nameof(Client.StateCode), "A client in India has a State or Union Territory.");

    public static readonly Error StateUnknown = Field("client.state-unknown", nameof(Client.StateCode), "The code is the GST code of no State or Union Territory today.");

    public static readonly Error StateNotOfGstin = Field("client.state-not-of-gstin", nameof(Client.StateCode), "The State is the one the first two digits of the GSTIN name.");

    public static readonly Error StateNotOfKind = Field("client.state-not-of-kind", nameof(Client.StateCode), "A client outside India has no Indian State.");

    public static readonly Error PinCodeRequired = Field("client.pin-code-required", nameof(Client.PostalCode), "A client in India has a PIN code.");

    public static readonly Error PinCodeInvalid = Field("client.pin-code-invalid", nameof(Client.PostalCode), $"A PIN code has {ClientProfile.PinCodeLength} digits and does not start with 0.");

    public static readonly Error PostalCodeInvalid = Field("client.postal-code-invalid", nameof(Client.PostalCode), $"A postal code has at most {ClientProfile.PostalCodeMaxLength} letters, digits, spaces and hyphens.");

    public static readonly Error CountryRequired = Field("client.country-required", nameof(Client.CountryCode), "A client outside India has a country.");

    public static readonly Error CountryUnknown = Field("client.country-unknown", nameof(Client.CountryCode), "The code is no country's ISO 3166-1 code, such as US.");

    public static readonly Error CountryNotIndia = Field("client.country-not-india", nameof(Client.CountryCode), "The country of a client in India is India.");

    public static readonly Error CountryNotAbroad = Field("client.country-not-abroad", nameof(Client.CountryCode), "The country of a client outside India is not India.");

    public static readonly Error InvoiceEmailInvalid = Field("client.invoice-email-invalid", nameof(Client.InvoiceEmail), "The email for invoices is one email address.");

    public static readonly Error PhoneNumberInvalid = Field("client.phone-number-invalid", nameof(Client.PhoneNumber), "The phone number is an international number starting with + and its country code, or an Indian number of ten digits with its area code.");

    public static readonly Error CurrencyRequired = Field("client.currency-required", nameof(Client.Currency), "A client outside India has a currency its invoices are in.");

    public static readonly Error CurrencyUnknown = Field("client.currency-unknown", nameof(Client.Currency), "The code is no ISO 4217 currency's code, such as USD.");

    public static readonly Error CurrencyNotRupees = Field("client.currency-not-rupees", nameof(Client.Currency), "The invoices of a client in India are in rupees.");

    public static readonly Error PaymentDaysOutOfRange = Field("client.payment-days-out-of-range", nameof(Client.PaymentDays), $"Payment is due 0 to {ClientProfile.MaxPaymentDays} days after the date of the invoice.");

    public static readonly Error TanInvalid = Field("client.tan-invalid", nameof(Client.Tan), "A TAN has 10 characters: four letters, five digits, then a letter.");

    public static readonly Error TanNotOfKind = Field("client.tan-not-of-kind", nameof(Client.Tan), "A client outside India has no TAN.");

    public static readonly Error TaxDeductionNotOfKind = Field("client.tax-deduction-not-of-kind", nameof(Client.TaxDeduction), "A client outside India deducts no Indian income tax from what it pays.");

    public static readonly Error VersionInvalid = Field("client.version-invalid", VersionMember, "The version is not one the API issued for a client.");

    public static readonly Error NotFound = Error.NotFound("client.not-found", "No client has this id.");

    public static Error GstinTaken(string legalName) => Error.Conflict("client.gstin-taken", $"The client {legalName} already has this GSTIN.");

    private static Error Field(string code, string member, string message) =>
        Error.Validation(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal) { [member] = [message] });
}
