using Dewiride.Erp.BuildingBlocks.Application.Commands;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Commands.CreateContact;

internal sealed record CreateContactCommand(Guid ClientId, ContactInput Contact) : ICommand<Guid>;
