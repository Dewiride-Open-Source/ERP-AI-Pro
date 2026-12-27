using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Clients.Core.Clients.Application;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Requests;

public sealed record CreateClientRequest(
    [property: Description("Kind of client: registered for a business in India with a GSTIN, unregistered for a client in India without one, specialEconomicZone for a unit or developer of a Special Economic Zone, overseas for a client outside India.")]
    [property: EnumDataType(typeof(ClientKind))]
    ClientKind Kind,
    [property: Description("GSTIN of a registered client or one in a Special Economic Zone, unique among the clients; absent for the other kinds.")]
    [property: StringLength(ClientLimits.NumberInputMaxLength)]
    string? Gstin,
    [property: Description("Legal name of the client, as its invoices print it.")]
    [property: Required]
    [property: StringLength(ClientLimits.NameMaxLength)]
    string? LegalName,
    [property: Description("Name the client trades under, when it is another one.")]
    [property: StringLength(ClientLimits.NameMaxLength)]
    string? TradeName,
    [property: Description("First line of the address its invoices print.")]
    [property: Required]
    [property: StringLength(ClientLimits.AddressLineMaxLength)]
    string? AddressLine1,
    [property: Description("Second line of that address.")]
    [property: StringLength(ClientLimits.AddressLineMaxLength)]
    string? AddressLine2,
    [property: Description("City of that address.")]
    [property: Required]
    [property: StringLength(ClientLimits.CityMaxLength)]
    string? City,
    [property: Description("GST code of the State or Union Territory of a client in India, two digits; a client with a GSTIN takes the State of its first two digits when it is absent. Absent for a client outside India.")]
    [property: StringLength(ClientLimits.StateCodeLength)]
    string? StateCode,
    [property: Description("PIN code of a client in India, six digits, or the postal code of one outside India, which may be absent.")]
    [property: StringLength(ClientLimits.PostalCodeMaxLength)]
    string? PostalCode,
    [property: Description("ISO 3166-1 code of the country of a client outside India, such as US; India when absent for the other kinds.")]
    [property: StringLength(ClientLimits.CountryCodeLength)]
    string? CountryCode,
    [property: Description("Email address the client takes invoices at.")]
    [property: StringLength(ClientLimits.EmailMaxLength)]
    string? InvoiceEmail,
    [property: Description("Phone number: an international number starting with + and its country code, or an Indian number of ten digits with its area code.")]
    [property: StringLength(ClientLimits.NumberInputMaxLength)]
    string? PhoneNumber,
    [property: Description("ISO 4217 code of the currency the invoices of a client outside India are in, such as USD; rupees when absent for the other kinds.")]
    [property: StringLength(ClientLimits.CurrencyLength)]
    string? Currency,
    [property: Description("Days after the date of an invoice its payment is due.")]
    [property: Required]
    [property: Range(0, ClientLimits.MaxPaymentDays)]
    int? PaymentDays,
    [property: Description("TAN of a client in India, which deducts tax from what it pays.")]
    [property: StringLength(ClientLimits.NumberInputMaxLength)]
    string? Tan,
    [property: Description("What a client in India takes the company's work for when it deducts income tax at source (TDS) from a payment: technicalServices, professionalServices, contractWork, or nothing when it deducts none; absent while that is not known, and for a client outside India.")]
    [property: EnumDataType(typeof(ClientTaxDeduction))]
    ClientTaxDeduction? TaxDeduction);
