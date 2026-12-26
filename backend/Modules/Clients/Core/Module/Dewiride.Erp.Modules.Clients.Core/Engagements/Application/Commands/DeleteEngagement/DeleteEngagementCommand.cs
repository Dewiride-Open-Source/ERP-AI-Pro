using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Engagements.Application.Commands.DeleteEngagement;

internal sealed record DeleteEngagementCommand(Guid ClientId, Guid Id) : ICommand<Guid>;
