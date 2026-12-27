using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Clients.Application.Commands.ImportClients;

internal sealed record ImportClientsCommand(IReadOnlyList<NewClient> Clients) : ICommand<ImportedClients>;
