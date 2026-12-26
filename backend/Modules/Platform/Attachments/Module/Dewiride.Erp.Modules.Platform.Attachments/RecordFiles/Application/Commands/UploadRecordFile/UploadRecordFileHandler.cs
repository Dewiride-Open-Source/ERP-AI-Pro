using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.UploadRecordFile;

internal sealed class UploadRecordFileHandler(RecordFileAccess access, IAttachmentService attachments) : ICommandHandler<UploadRecordFileCommand, AttachmentDetails>
{
    public async Task<Result<AttachmentDetails>> HandleAsync(UploadRecordFileCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var record = await access.RequireAsync(command.Record, RecordFileRights.Change, cancellationToken).ConfigureAwait(false);

        return record.IsFailure
            ? record.Error!
            : await attachments.UploadAsync(new AttachmentUpload(command.FileName, command.ContentType, command.Content, record.Value), cancellationToken).ConfigureAwait(false);
    }
}
