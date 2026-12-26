using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;

namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.UploadRecordFile;

internal sealed record UploadRecordFileCommand(RequestedRecord Record, string? FileName, string? ContentType, Stream Content) : ICommand<AttachmentDetails>;
