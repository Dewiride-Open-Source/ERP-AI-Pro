using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;

namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Queries.ListRecordFiles;

internal sealed record ListRecordFilesQuery(RequestedRecord Record, ListRequest Request) : IQuery<PagedResult<AttachmentDetails>>;
