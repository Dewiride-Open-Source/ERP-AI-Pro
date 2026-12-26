using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Commands.CreateEngagement;

internal sealed record CreateEngagementCommand(Guid ClientId, EngagementInput Engagement) : ICommand<Guid>;
