using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Application.Queries.ListEmails;

internal sealed class ListEmailsHandler(IEmailLog log) : IQueryHandler<ListEmailsQuery, PagedResult<EmailDetails>>
{
    public Task<Result<PagedResult<EmailDetails>>> HandleAsync(ListEmailsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        return log.ListAsync(query.Request, cancellationToken);
    }
}
