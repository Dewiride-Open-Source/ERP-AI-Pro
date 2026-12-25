using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.CreateClient;

internal sealed record CreateClientCommand(ClientInput Client) : ICommand<Guid>;
