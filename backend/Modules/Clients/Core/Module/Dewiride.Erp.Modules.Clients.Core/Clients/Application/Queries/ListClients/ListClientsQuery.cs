using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Queries.ListClients;

internal sealed record ListClientsQuery(ListRequest Request) : IQuery<PagedResult<ClientDetails>>;
