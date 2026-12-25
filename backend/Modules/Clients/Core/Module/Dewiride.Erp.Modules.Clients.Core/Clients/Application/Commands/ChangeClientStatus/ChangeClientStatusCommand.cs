using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ChangeClientStatus;

internal sealed record ChangeClientStatusCommand(Guid Id, ClientStatus Status, string Version) : ICommand<Guid>;
