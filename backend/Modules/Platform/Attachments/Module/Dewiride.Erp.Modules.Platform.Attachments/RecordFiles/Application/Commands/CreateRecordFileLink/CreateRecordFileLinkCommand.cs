using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;

namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.CreateRecordFileLink;

internal sealed record CreateRecordFileLinkCommand(RequestedRecord Record, AttachmentId Id) : ICommand<DownloadLinkDetails>;
