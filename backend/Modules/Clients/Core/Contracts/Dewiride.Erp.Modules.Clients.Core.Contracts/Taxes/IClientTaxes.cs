namespace Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

// The taxes of an invoice for services dated on the day, and of a payment made on it. Null means no client has the id.
public interface IClientTaxes
{
    Task<ClientTaxes?> FindAsync(Guid clientId, DateOnly on, CancellationToken cancellationToken);
}
