using Dewiride.Erp.BuildingBlocks.Application.Queries;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Queries.GetEngagement;

internal sealed record GetEngagementQuery(Guid ClientId, Guid Id) : IQuery<EngagementDetails>;
