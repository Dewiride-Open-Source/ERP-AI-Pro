using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Commands.ChangeEngagement;

internal sealed record ChangeEngagementCommand(Guid ClientId, Guid Id, EngagementInput Engagement, string Version) : ICommand<Guid>;
