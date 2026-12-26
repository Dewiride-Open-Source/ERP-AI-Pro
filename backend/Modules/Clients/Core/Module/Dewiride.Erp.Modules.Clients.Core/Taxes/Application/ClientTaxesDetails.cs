using Dewiride.Erp.Modules.Clients.Core.Contracts.Taxes;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application;

internal sealed record ClientTaxesDetails(DateOnly On, ClientTaxes Taxes, string? CompanyStateName);
