using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Commands.ChangeContact;

internal sealed record ChangeContactCommand(Guid ClientId, Guid Id, ContactInput Contact, string Version) : ICommand<Guid>;
