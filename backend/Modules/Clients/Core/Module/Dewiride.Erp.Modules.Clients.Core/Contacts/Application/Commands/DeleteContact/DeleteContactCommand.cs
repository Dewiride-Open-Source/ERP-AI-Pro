using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Commands.DeleteContact;

internal sealed record DeleteContactCommand(Guid ClientId, Guid Id) : ICommand<Guid>;
