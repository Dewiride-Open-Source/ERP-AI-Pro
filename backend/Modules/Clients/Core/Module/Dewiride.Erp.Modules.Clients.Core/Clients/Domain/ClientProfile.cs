using Dewiride.Erp.BuildingBlocks.Kernel.Contact;
using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.BuildingBlocks.Kernel.Taxation;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

// What a person entered of a client, tidied and complete for the client's kind, with nothing that another kind has. CGST Rule 46
// asks an invoice for the recipient's name and address with the GSTIN of a registered one (clause (d)) and the State of an
// unregistered one (clause (e)), and an export invoice for the name, address and country of destination (its proviso). The
// Invoice Registration Portal takes at most 100 characters in a name, a line of an address and a city.
internal sealed record ClientProfile
{
    public const string India = "IN";

    public const int NameMaxLength = 100;

    public const int AddressLineMaxLength = 100;

    public const int CityMaxLength = 100;

    public const int CountryCodeLength = 2;

    public const int PinCodeLength = 6;

    public const int PostalCodeMaxLength = 16;

    public const int MaxPaymentDays = 365;

    private ClientProfile()
    {
    }

    public required RecipientKind Kind { get; init; }

    public required string? Gstin { get; init; }

    public required string LegalName { get; init; }

    public required string? TradeName { get; init; }

    public required string AddressLine1 { get; init; }

    public required string? AddressLine2 { get; init; }

    public required string City { get; init; }

    public required string? StateCode { get; init; }

    public required string? PostalCode { get; init; }

    public required string CountryCode { get; init; }

    public required string? InvoiceEmail { get; init; }

    public required string? PhoneNumber { get; init; }

    public required Currency Currency { get; init; }

    public required int PaymentDays { get; init; }

    public required string? Tan { get; init; }

    public static Result<ClientProfile> From(ClientEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var numbers = TaxNumbers(entry);
        if (numbers.IsFailure)
        {
            return numbers.Error!;
        }

        var names = Names(entry);
        if (names.IsFailure)
        {
            return names.Error!;
        }

        var address = Address(entry);
        if (address.IsFailure)
        {
            return address.Error!;
        }

        var place = entry.Kind == RecipientKind.Overseas ? PlaceAbroad(entry) : PlaceInIndia(entry, numbers.Value.Gstin);
        if (place.IsFailure)
        {
            return place.Error!;
        }

        var contact = Contact(entry);
        if (contact.IsFailure)
        {
            return contact.Error!;
        }

        var currency = InvoiceCurrency(entry);
        if (currency.IsFailure)
        {
            return currency.Error!;
        }

        if (entry.PaymentDays is < 0 or > MaxPaymentDays)
        {
            return ClientErrors.PaymentDaysOutOfRange;
        }

        return new ClientProfile
        {
            Kind = entry.Kind,
            Gstin = numbers.Value.Gstin,
            LegalName = names.Value.Legal,
            TradeName = names.Value.Trade,
            AddressLine1 = address.Value.Line1,
            AddressLine2 = address.Value.Line2,
            City = address.Value.City,
            StateCode = place.Value.StateCode,
            PostalCode = place.Value.PostalCode,
            CountryCode = place.Value.CountryCode,
            InvoiceEmail = contact.Value.Email,
            PhoneNumber = contact.Value.PhoneNumber,
            Currency = currency.Value,
            PaymentDays = entry.PaymentDays,
            Tan = numbers.Value.Tan,
        };
    }

    private static Result<(string? Gstin, string? Tan)> TaxNumbers(ClientEntry entry)
    {
        string? gstin = null;
        var typed = Blank(entry.Gstin);
        if (entry.Kind is RecipientKind.Registered or RecipientKind.SpecialEconomicZone)
        {
            if (typed is null)
            {
                return ClientErrors.GstinRequired;
            }

            if (!Gstins.TryNormalise(typed, out gstin))
            {
                return ClientErrors.GstinInvalid;
            }
        }
        else if (typed is not null)
        {
            return ClientErrors.GstinNotOfKind;
        }

        if (Blank(entry.Tan) is not { } deductor)
        {
            return (gstin, null);
        }

        if (entry.Kind == RecipientKind.Overseas)
        {
            return ClientErrors.TanNotOfKind;
        }

        if (!Tans.TryNormalise(deductor, out var tan))
        {
            return ClientErrors.TanInvalid;
        }

        return (gstin, tan);
    }

    private static Result<(string Legal, string? Trade)> Names(ClientEntry entry)
    {
        if (OneLine(entry.LegalName) is not { } legal)
        {
            return ClientErrors.LegalNameRequired;
        }

        if (legal.Length > NameMaxLength)
        {
            return ClientErrors.LegalNameTooLong;
        }

        var trade = OneLine(entry.TradeName);
        if (trade?.Length > NameMaxLength)
        {
            return ClientErrors.TradeNameTooLong;
        }

        return (legal, trade);
    }

    private static Result<(string Line1, string? Line2, string City)> Address(ClientEntry entry)
    {
        if (OneLine(entry.AddressLine1) is not { } line1)
        {
            return ClientErrors.AddressLine1Required;
        }

        if (line1.Length > AddressLineMaxLength)
        {
            return ClientErrors.AddressLine1TooLong;
        }

        var line2 = OneLine(entry.AddressLine2);
        if (line2?.Length > AddressLineMaxLength)
        {
            return ClientErrors.AddressLine2TooLong;
        }

        if (OneLine(entry.City) is not { } city)
        {
            return ClientErrors.CityRequired;
        }

        if (city.Length > CityMaxLength)
        {
            return ClientErrors.CityTooLong;
        }

        return (line1, line2, city);
    }

    // The first two digits of a GSTIN are the State the business is registered in, so its address is there; the same company
    // has another GSTIN in every other State it is registered in.
    private static Result<(string? StateCode, string? PostalCode, string CountryCode)> PlaceInIndia(ClientEntry entry, string? gstin)
    {
        var state = Blank(entry.StateCode);
        if (gstin is not null)
        {
            var registered = Gstins.StateCodeOf(gstin);
            if (state is not null && !string.Equals(state, registered, StringComparison.Ordinal))
            {
                return ClientErrors.StateNotOfGstin;
            }

            state = registered;
        }

        if (state is null)
        {
            return ClientErrors.StateRequired;
        }

        if (state.Length != Gstins.StateCodeLength || !state.All(char.IsAsciiDigit))
        {
            return ClientErrors.StateUnknown;
        }

        var pinCode = new string([.. (entry.PostalCode ?? string.Empty).Where(character => !char.IsWhiteSpace(character))]);
        if (pinCode.Length == 0)
        {
            return ClientErrors.PinCodeRequired;
        }

        if (pinCode.Length != PinCodeLength || !pinCode.All(char.IsAsciiDigit) || pinCode[0] == '0')
        {
            return ClientErrors.PinCodeInvalid;
        }

        if (Blank(entry.CountryCode) is { } country && !string.Equals(country, India, StringComparison.OrdinalIgnoreCase))
        {
            return ClientErrors.CountryNotIndia;
        }

        return (state, pinCode, India);
    }

    private static Result<(string? StateCode, string? PostalCode, string CountryCode)> PlaceAbroad(ClientEntry entry)
    {
        if (Blank(entry.StateCode) is not null)
        {
            return ClientErrors.StateNotOfKind;
        }

        var postalCode = OneLine(entry.PostalCode)?.ToUpperInvariant();
        if (postalCode is not null && (postalCode.Length > PostalCodeMaxLength || !postalCode.All(character => char.IsAsciiLetterOrDigit(character) || character is ' ' or '-')))
        {
            return ClientErrors.PostalCodeInvalid;
        }

        if (Blank(entry.CountryCode)?.ToUpperInvariant() is not { } country)
        {
            return ClientErrors.CountryRequired;
        }

        if (string.Equals(country, India, StringComparison.Ordinal))
        {
            return ClientErrors.CountryNotAbroad;
        }

        if (country.Length != CountryCodeLength || !country.All(char.IsAsciiLetterUpper))
        {
            return ClientErrors.CountryUnknown;
        }

        return (null, postalCode, country);
    }

    private static Result<(string? Email, string? PhoneNumber)> Contact(ClientEntry entry)
    {
        var email = Blank(entry.InvoiceEmail);
        if (email is not null && !EmailAddresses.IsWellFormed(email))
        {
            return ClientErrors.InvoiceEmailInvalid;
        }

        string? phoneNumber = null;
        if (Blank(entry.PhoneNumber) is { } typed && !PhoneNumbers.TryNormalise(typed, landlines: true, out phoneNumber))
        {
            return ClientErrors.PhoneNumberInvalid;
        }

        return (email, phoneNumber);
    }

    private static Result<Currency> InvoiceCurrency(ClientEntry entry)
    {
        var code = Blank(entry.Currency)?.ToUpperInvariant();
        if (entry.Kind != RecipientKind.Overseas)
        {
            return code is null || string.Equals(code, Currency.Inr.Code, StringComparison.Ordinal) ? Currency.Inr : ClientErrors.CurrencyNotRupees;
        }

        if (code is null)
        {
            return ClientErrors.CurrencyRequired;
        }

        return Currency.TryFromCode(code, out var currency) ? currency : ClientErrors.CurrencyUnknown;
    }

    private static string? Blank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    // Text pasted from a letterhead or a certificate can hold line breaks, tabs and runs of spaces, which print as one space.
    private static string? OneLine(string? text)
    {
        var words = new string([.. (text ?? string.Empty).Select(character => char.IsWhiteSpace(character) || char.IsControl(character) ? ' ' : character)])
            .Split(' ', StringSplitOptions.RemoveEmptyEntries);

        return words.Length == 0 ? null : string.Join(' ', words);
    }
}
