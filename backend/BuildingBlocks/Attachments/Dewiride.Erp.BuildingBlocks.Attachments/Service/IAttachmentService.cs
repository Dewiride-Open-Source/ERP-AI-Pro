using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.Attachments.Service;

// A file belongs to one record or to none. A call that lists files, links to one or deletes one names the record it must belong to, or
// null for a file of no record, so whoever may see the files of one record never reaches a file of another; GetAsync and OpenAsync take
// any file, because the ERP itself uses them.
public interface IAttachmentService
{
    UploadPolicy GetUploadPolicy();

    Task<Result<AttachmentDetails>> UploadAsync(AttachmentUpload upload, CancellationToken cancellationToken);

    Task<Result<AttachmentDetails>> GetAsync(AttachmentId id, CancellationToken cancellationToken);

    Task<Result<PagedResult<AttachmentDetails>>> ListAsync(OwningRecord? record, ListRequest request, CancellationToken cancellationToken);

    Task<Result> DeleteAsync(AttachmentId id, OwningRecord? record, CancellationToken cancellationToken);

    Task<Result<DownloadLinkDetails>> CreateDownloadLinkAsync(AttachmentId id, OwningRecord? record, CancellationToken cancellationToken);

    // For the ERP's own use of a stored file, such as the attachment of an email. Nobody downloads it, so nothing is recorded; a
    // person's download always goes through a link.
    Task<Result<AttachmentDownload>> OpenAsync(AttachmentId id, CancellationToken cancellationToken);

    Task<Result<AttachmentDownload>> OpenDownloadAsync(AttachmentId id, string? token, CancellationToken cancellationToken);
}
