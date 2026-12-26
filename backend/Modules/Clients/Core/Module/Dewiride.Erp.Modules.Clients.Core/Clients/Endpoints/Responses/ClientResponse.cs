using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;

/// <summary>A client the company invoices.</summary>
/// <param name="Id">Identifier of the client.</param>
/// <param name="Kind">Kind of client: registered, unregistered, specialEconomicZone or overseas.</param>
/// <param name="Gstin">GSTIN of a registered client or one in a Special Economic Zone; null for the other kinds.</param>
/// <param name="LegalName">Legal name of the client, as its invoices print it.</param>
/// <param name="TradeName">Name the client trades under; null when none is recorded.</param>
/// <param name="AddressLine1">First line of the address its invoices print.</param>
/// <param name="AddressLine2">Second line of that address; null when it has none.</param>
/// <param name="City">City of that address.</param>
/// <param name="StateCode">GST code of the State or Union Territory of a client in India; null outside India.</param>
/// <param name="StateName">Name of that State or Union Territory.</param>
/// <param name="PostalCode">PIN code of a client in India, or the postal code of one outside India; null when none is recorded.</param>
/// <param name="CountryCode">ISO 3166-1 code of the client's country.</param>
/// <param name="CountryName">Name of that country.</param>
/// <param name="InvoiceEmail">Email address the client takes invoices at; null when none is recorded.</param>
/// <param name="PhoneNumber">Phone number in international form, + and its country code first; null when none is recorded.</param>
/// <param name="Currency">ISO 4217 code of the currency the client's invoices are in.</param>
/// <param name="PaymentDays">Days after the date of an invoice its payment is due.</param>
/// <param name="Tan">TAN of a client in India that deducts tax from what it pays; null when none is recorded.</param>
/// <param name="TaxDeduction">What a client in India takes the company's work for when it deducts tax from a payment: technicalServices, professionalServices, contractWork, or nothing when it deducts none; null until somebody chooses it, and always outside India.</param>
/// <param name="Status">Whether the company still works for the client.</param>
/// <param name="Version">Version of the client, which a change names to be refused when the client changed since.</param>
internal sealed record ClientResponse(
    Guid Id,
    ClientKind Kind,
    string? Gstin,
    string LegalName,
    string? TradeName,
    string AddressLine1,
    string? AddressLine2,
    string City,
    string? StateCode,
    string? StateName,
    string? PostalCode,
    string CountryCode,
    string? CountryName,
    string? InvoiceEmail,
    string? PhoneNumber,
    string Currency,
    int PaymentDays,
    string? Tan,
    ClientTaxDeduction? TaxDeduction,
    ClientStatus Status,
    string Version);
