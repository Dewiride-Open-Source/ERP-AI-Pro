using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.Modules.Platform.Attachments.Contracts.Files;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Application.Commands.CreateDownloadLink;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Application.Commands.RedeemDownloadLink;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Application.Commands.UploadAttachment;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints.Requests;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints.Responses;
using Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints.Uploads;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Modules.Platform.Attachments.Files.Endpoints;

internal static class TransferEndpoints
{
    public const string TimeoutPolicy = "platform.attachments.transfer";

    public const string UploadConcurrencyPolicy = "platform.attachments.uploads";

    public const string DownloadRouteName = "Platform.Attachments.Download";

    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/", UploadAsync)
            .WithName("Platform.Attachments.Upload")
            .WithSummary("Stores one file sent as a multipart/form-data part with a file name.")
            .RequirePermission(AttachmentsPermissions.Upload)
            .ReceivesOneFile();

        group.MapPost("/{id:guid}/download-links", CreateDownloadLinkAsync)
            .WithName("Platform.Attachments.CreateDownloadLink")
            .WithSummary("Creates a short-lived link that downloads the attachment for the person asking.")
            .RequirePermission(AttachmentsPermissions.Read);

        group.MapGet("/{id:guid}/content", RedeemDownloadLinkAsync)
            .WithName(DownloadRouteName)
            .WithSummary("Streams the original file for a valid, unexpired link of the person asking.")
            .RequirePermission(AttachmentsPermissions.Read)
            .Produces<Stream>(StatusCodes.Status200OK, "application/octet-stream")
            .WithRequestTimeout(TimeoutPolicy);
    }

    public static DownloadLinkResponse ToResponse(DownloadLinkDetails link, Guid id, LinkGenerator links, HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(link);

        return new DownloadLinkResponse(PathTo(links, httpContext, DownloadRouteName, new { id, link = link.Token }), link.ExpiresAt);
    }

    private static async Task<Results<Created<AttachmentResponse>, ProblemHttpResult>> UploadAsync(
        HttpRequest request,
        LinkGenerator links,
        ICommandHandler<UploadAttachmentCommand, AttachmentDetails> handler,
        CancellationToken cancellationToken)
    {
        var stored = await UploadRoute.StoreAsync(
            request,
            file => handler.HandleAsync(new UploadAttachmentCommand(file.FileName, file.ContentType, file.Content), cancellationToken),
            cancellationToken);

        return stored.IsSuccess
            ? TypedResults.Created(PathTo(links, request.HttpContext, AttachmentEndpoints.GetRouteName, new { id = stored.Value.Id.Value }), AttachmentEndpoints.ToResponse(stored.Value))
            : stored.Error!.ToProblem();
    }

    private static async Task<Results<Ok<DownloadLinkResponse>, ProblemHttpResult>> CreateDownloadLinkAsync(
        Guid id,
        HttpContext httpContext,
        LinkGenerator links,
        ICommandHandler<CreateDownloadLinkCommand, DownloadLinkDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CreateDownloadLinkCommand(AttachmentId.From(id)), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value, id, links, httpContext)) : result.Error!.ToProblem();
    }

    private static async Task<Results<FileStreamHttpResult, ProblemHttpResult>> RedeemDownloadLinkAsync(
        Guid id,
        [AsParameters] RedeemDownloadLinkRequest link,
        HttpResponse response,
        ICommandHandler<RedeemDownloadLinkCommand, AttachmentDownload> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new RedeemDownloadLinkCommand(AttachmentId.From(id), link.Link), cancellationToken);
        if (result.IsFailure)
        {
            return result.Error!.ToProblem();
        }

        // The decrypting stream cannot seek, so the result would send no length of its own; the recorded size lets a browser
        // show progress and recognise a download that broke off.
        response.ContentLength = result.Value.SizeBytes;

        return TypedResults.Stream(result.Value.Content, result.Value.ContentType, result.Value.FileName);
    }

    private static string PathTo(LinkGenerator links, HttpContext httpContext, string routeName, object values) =>
        links.GetPathByName(httpContext, routeName, values)
        ?? throw new InvalidOperationException($"No endpoint is named '{routeName}'.");
}
