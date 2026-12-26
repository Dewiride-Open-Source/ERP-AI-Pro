using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;

namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.DeleteRecordFile;

internal sealed record DeleteRecordFileCommand(RequestedRecord Record, AttachmentId Id) : ICommand<AttachmentId>;
