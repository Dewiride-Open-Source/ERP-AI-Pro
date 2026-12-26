using Dewiride.Erp.BuildingBlocks.Application.Queries;

namespace Dewiride.Erp.Modules.Clients.Core.Taxes.Application.Queries.GetClientTaxes;

internal sealed record GetClientTaxesQuery(Guid ClientId, DateOnly? On) : IQuery<ClientTaxesDetails>;
