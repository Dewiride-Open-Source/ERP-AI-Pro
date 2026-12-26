using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Queries.ListEngagements;

internal sealed record ListEngagementsQuery(Guid ClientId, ListRequest Request) : IQuery<PagedResult<EngagementSummary>>;
