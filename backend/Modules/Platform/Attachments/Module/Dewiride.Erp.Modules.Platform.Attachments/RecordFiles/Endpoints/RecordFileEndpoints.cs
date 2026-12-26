using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.Modules.Platform.Attachments.Contracts.Files;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints.Responses;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints.Uploads;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.CreateRecordFileLink;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.DeleteRecordFile;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Commands.UploadRecordFile;
using Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Application.Queries.ListRecordFiles;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Modules.Platform.Attachments.RecordFiles.Endpoints;

// recordType is the change key of the record's type, such as clients.core.engagements. The permission of these routes opens no record:
// what the caller may do with the files of one is asked of the module that keeps it.
internal static class RecordFileEndpoints
{
    private const string FilesOfARecord = "/records/{recordType}/{recordId:guid}/files";

    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet(FilesOfARecord, ListAsync)
            .WithName("Platform.Attachments.ListRecordFiles")
            .WithSummary("Lists the files that belong to one record, newest first unless the caller sorts them.")
            .RequirePermission(AttachmentsPermissions.UseRecordFiles);

        group.MapPost(FilesOfARecord, UploadAsync)
            .WithName("Platform.Attachments.UploadRecordFile")
            .WithSummary("Stores one file sent as a multipart/form-data part with a file name, belonging to the record.")
            .RequirePermission(AttachmentsPermissions.UseRecordFiles)
            .ReceivesOneFile();

        group.MapPost($"{FilesOfARecord}/{{id:guid}}/download-links", CreateDownloadLinkAsync)
            .WithName("Platform.Attachments.CreateRecordFileLink")
            .WithSummary("Creates a short-lived link that downloads a file of the record for the person asking.")
            .RequirePermission(AttachmentsPermissions.UseRecordFiles);

        group.MapDelete($"{FilesOfARecord}/{{id:guid}}", DeleteAsync)
            .WithName("Platform.Attachments.DeleteRecordFile")
            .WithSummary("Deletes a file of the record; its download links stop working.")
            .RequirePermission(AttachmentsPermissions.UseRecordFiles);
    }

    private static async Task<Results<Ok<PagedResponse<AttachmentResponse>>, ProblemHttpResult>> ListAsync(
        string recordType,
        Guid recordId,
        [AsParameters] PagingParameters paging,
        ICallerPermissions permissions,
        IQueryHandler<ListRecordFilesQuery, PagedResult<AttachmentDetails>> handler,
        CancellationToken cancellationToken)
    {
        var request = paging.ToListRequest();
        if (request.IsFailure)
        {
            return request.Error!.ToProblem();
        }

        var result = await handler.HandleAsync(new ListRecordFilesQuery(new RequestedRecord(recordType, recordId, permissions.Holds), request.Value), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse(AttachmentEndpoints.ToResponse)) : result.Error!.ToProblem();
    }

    private static async Task<Results<Created<AttachmentResponse>, ProblemHttpResult>> UploadAsync(
        string recordType,
        Guid recordId,
        HttpRequest request,
        ICallerPermissions permissions,
        ICommandHandler<UploadRecordFileCommand, AttachmentDetails> handler,
        CancellationToken cancellationToken)
    {
        var record = new RequestedRecord(recordType, recordId, permissions.Holds);
        var stored = await UploadRoute.StoreAsync(
            request,
            file => handler.HandleAsync(new UploadRecordFileCommand(record, file.FileName, file.ContentType, file.Content), cancellationToken),
            cancellationToken);

        return stored.IsSuccess ? TypedResults.Created((string?)null, AttachmentEndpoints.ToResponse(stored.Value)) : stored.Error!.ToProblem();
    }

    private static async Task<Results<Ok<DownloadLinkResponse>, ProblemHttpResult>> CreateDownloadLinkAsync(
        string recordType,
        Guid recordId,
        Guid id,
        HttpContext httpContext,
        LinkGenerator links,
        ICallerPermissions permissions,
        ICommandHandler<CreateRecordFileLinkCommand, DownloadLinkDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CreateRecordFileLinkCommand(new RequestedRecord(recordType, recordId, permissions.Holds), AttachmentId.From(id)), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(TransferEndpoints.ToResponse(result.Value, id, links, httpContext)) : result.Error!.ToProblem();
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(
        string recordType,
        Guid recordId,
        Guid id,
        ICallerPermissions permissions,
        ICommandHandler<DeleteRecordFileCommand, AttachmentId> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new DeleteRecordFileCommand(new RequestedRecord(recordType, recordId, permissions.Holds), AttachmentId.From(id)), cancellationToken);

        return result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToProblem();
    }
}
