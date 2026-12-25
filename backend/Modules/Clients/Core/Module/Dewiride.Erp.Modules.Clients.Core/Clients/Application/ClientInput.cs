using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application;

internal sealed record ClientInput(
    ClientKind Kind,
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
    string? Tan)
{
    public ClientEntry ToEntry() =>
        new(
            ClientKinds.ToRecipientKind(Kind),
            Gstin,
            LegalName,
            TradeName,
            AddressLine1,
            AddressLine2,
            City,
            StateCode,
            PostalCode,
            CountryCode,
            InvoiceEmail,
            PhoneNumber,
            Currency,
            PaymentDays,
            Tan);
}
