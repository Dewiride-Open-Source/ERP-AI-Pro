using Dewiride.Erp.BuildingBlocks.Application.Queries;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Queries.GetClient;

internal sealed record GetClientQuery(Guid Id) : IQuery<ClientDetails>;
