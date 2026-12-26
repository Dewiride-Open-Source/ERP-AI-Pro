using Dewiride.Erp.BuildingBlocks.Application.Queries;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Queries.GetContact;

internal sealed record GetContactQuery(Guid ClientId, Guid Id) : IQuery<ContactDetails>;
