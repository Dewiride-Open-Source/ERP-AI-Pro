using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email.Log;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Application.Queries.ListEmails;

internal sealed record ListEmailsQuery(ListRequest Request) : IQuery<PagedResult<EmailDetails>>;
