namespace Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

internal sealed record ClientEntry(
    RecipientKind Kind,
    string? Gstin,
    string? LegalName,
    string? TradeName,
    string? AddressLine1,
    string? AddressLine2,
    string? City,
    string? StateCode,
    string? PostalCode,
    string? CountryCode,
    string? InvoiceEmail,
    string? PhoneNumber,
    string? Currency,
    int PaymentDays,
    string? Tan);
