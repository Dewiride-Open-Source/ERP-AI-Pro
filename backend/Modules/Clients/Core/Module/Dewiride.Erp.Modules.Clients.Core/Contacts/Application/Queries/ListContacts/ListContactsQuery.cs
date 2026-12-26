using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application.Queries.ListContacts;

internal sealed record ListContactsQuery(Guid ClientId, ListRequest Request) : IQuery<PagedResult<ContactDetails>>;
