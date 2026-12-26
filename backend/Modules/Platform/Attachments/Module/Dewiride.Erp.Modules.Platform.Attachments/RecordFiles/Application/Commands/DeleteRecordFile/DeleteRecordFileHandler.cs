using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Records;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.DeleteRecordFile;

internal sealed class DeleteRecordFileHandler(RecordFileAccess access, IAttachmentService attachments) : ICommandHandler<DeleteRecordFileCommand, AttachmentId>
{
    public async Task<Result<AttachmentId>> HandleAsync(DeleteRecordFileCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var record = await access.RequireAsync(command.Record, RecordFileRights.Change, cancellationToken).ConfigureAwait(false);
        if (record.IsFailure)
        {
            return record.Error!;
        }

        var deleted = await attachments.DeleteAsync(command.Id, record.Value, cancellationToken).ConfigureAwait(false);

        return deleted.IsSuccess ? command.Id : deleted.Error!;
    }
}
