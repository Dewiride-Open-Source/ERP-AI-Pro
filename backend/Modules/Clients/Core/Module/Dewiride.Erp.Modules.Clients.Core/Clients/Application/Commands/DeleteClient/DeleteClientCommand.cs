using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.DeleteClient;

internal sealed record DeleteClientCommand(Guid Id) : ICommand<Guid>;
