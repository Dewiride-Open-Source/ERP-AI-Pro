using Dewiride.Erp.BuildingBlocks.Kernel.Monetary;
using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application;

internal sealed record ClientDetails(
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
    Currency Currency,
    int PaymentDays,
    string? Tan,
    ClientTaxDeduction? TaxDeduction,
    ClientStatus Status,
    string Version)
{
    public static ClientDetails From(Client client, PlaceNames names)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(names);

        return new(
            client.Id.Value,
            ClientKinds.ToClientKind(client.Kind),
            client.Gstin,
            client.LegalName,
            client.TradeName,
            client.AddressLine1,
            client.AddressLine2,
            client.City,
            client.StateCode,
            names.StateOf(client.StateCode),
            client.PostalCode,
            client.CountryCode,
            names.CountryOf(client.CountryCode),
            client.InvoiceEmail,
            client.PhoneNumber,
            client.Currency,
            client.PaymentDays,
            client.Tan,
            client.TaxDeduction is { } withheld ? ClientTaxDeductions.ToTaxDeduction(withheld) : null,
            client.Status == ActivityStatus.Active ? ClientStatus.Active : ClientStatus.Inactive,
            RecordVersion.Encode(client.RowVersion));
    }
}
