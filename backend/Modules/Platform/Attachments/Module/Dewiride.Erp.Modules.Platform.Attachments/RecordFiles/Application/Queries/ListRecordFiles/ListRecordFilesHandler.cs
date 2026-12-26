using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Queries.ListRecordFiles;

internal sealed class ListRecordFilesHandler(RecordFileAccess access, IAttachmentService attachments) : IQueryHandler<ListRecordFilesQuery, PagedResult<AttachmentDetails>>
{
    public async Task<Result<PagedResult<AttachmentDetails>>> HandleAsync(ListRecordFilesQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var record = await access.RequireAsync(query.Record, RecordFileRights.Read, cancellationToken).ConfigureAwait(false);

        return record.IsFailure
            ? record.Error!
            : await attachments.ListAsync(record.Value, query.Request, cancellationToken).ConfigureAwait(false);
    }
}
