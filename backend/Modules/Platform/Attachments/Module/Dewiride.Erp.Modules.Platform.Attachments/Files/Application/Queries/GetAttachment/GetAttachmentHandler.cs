using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Platform.Attachments.Files.Application.Queries.GetAttachment;

internal sealed class GetAttachmentHandler(IAttachmentService attachments) : IQueryHandler<GetAttachmentQuery, AttachmentDetails>
{
    public async Task<Result<AttachmentDetails>> HandleAsync(GetAttachmentQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var attachment = await attachments.GetAsync(query.Id, cancellationToken).ConfigureAwait(false);

        return attachment.IsSuccess && attachment.Value.Record is not null ? AttachmentErrors.NotFound : attachment;
    }
}
