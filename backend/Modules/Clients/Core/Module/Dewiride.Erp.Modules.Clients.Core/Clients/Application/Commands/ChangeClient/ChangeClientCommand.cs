using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ChangeClient;

internal sealed record ChangeClientCommand(Guid Id, ClientInput Client, string Version) : ICommand<Guid>;
