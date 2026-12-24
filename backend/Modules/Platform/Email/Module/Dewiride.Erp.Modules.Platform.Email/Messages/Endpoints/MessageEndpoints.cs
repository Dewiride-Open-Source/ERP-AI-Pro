using Dewiride.Erp.BuildingBlocks.Application.Commands;
using Dewiride.Erp.BuildingBlocks.Application.Queries;
using Dewiride.Erp.BuildingBlocks.Application.Queries.Paging;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Log;
using Dewiride.Erp.BuildingBlocks.Endpoints.Authorization;
using Dewiride.Erp.BuildingBlocks.Endpoints.Paging;
using Dewiride.Erp.BuildingBlocks.Endpoints.Results;
using Dewiride.Erp.BuildingBlocks.Idempotency.Http;
using Dewiride.Erp.Modules.Platform.Email.Contracts;
using Dewiride.Erp.Modules.Platform.Email.Messages.Application.Commands.SendEmailAgain;
using Dewiride.Erp.Modules.Platform.Email.Messages.Application.Commands.SendTestEmail;
using Dewiride.Erp.Modules.Platform.Email.Messages.Application.Queries.GetEmailDelivery;
using Dewiride.Erp.Modules.Platform.Email.Messages.Application.Queries.ListEmails;
using Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints.Responses;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints;

// A test is an email of its own, so asking for one takes an idempotency key. Sending an email again puts the run that sends it
// back, so a repeat finds the email waiting and is refused.
internal static class MessageEndpoints
{
    public const string GetDeliveryRouteName = "Platform.Email.GetEmailDelivery";

    public const string ListRouteName = "Platform.Email.ListEmails";

    public const string SendTestRouteName = "Platform.Email.SendTestEmail";

    public const string SendAgainRouteName = "Platform.Email.SendEmailAgain";

    public static void Map(RouteGroupBuilder group)
    {
        group.MapGet("/delivery", GetDeliveryAsync)
            .WithName(GetDeliveryRouteName)
            .WithSummary("Describes how this ERP sends its emails and from which address, or that it is not set up to send any.")
            .RequirePermission(EmailPermissions.Read);

        group.MapGet("/messages", ListAsync)
            .WithName(ListRouteName)
            .WithSummary("Lists the emails of every module, newest first unless the caller sorts them, each with where it stands and why it could not be sent; the text of an email is never answered.")
            .RequirePermission(EmailPermissions.Read);

        group.MapPost("/messages/tests", SendTestAsync)
            .WithName(SendTestRouteName)
            .WithSummary("Sends a test email to the work email of the caller's own record and answers it as it waits to be sent.")
            .RequirePermission(EmailPermissions.Send)
            .RequireIdempotencyKey()
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/messages/{id:guid}/send-again", SendAgainAsync)
            .WithName(SendAgainRouteName)
            .WithSummary("Sends again, at once, an email that could not be sent or that waits for its next try.")
            .RequirePermission(EmailPermissions.Send)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status422UnprocessableEntity);
    }

    private static EmailResponse ToResponse(EmailDetails details) =>
        new(
            details.Id.Value,
            details.Kind,
            [.. details.Recipients.Select(recipient => new EmailRecipientResponse(recipient.Name, recipient.Address))],
            details.Subject,
            details.AttachmentCount,
            details.QueuedAt,
            details.State,
            details.SentAt,
            details.NextTryAt,
            details.Problem?.Code,
            details.Problem?.Message);

    private static async Task<Results<Ok<EmailDeliveryResponse>, ProblemHttpResult>> GetDeliveryAsync(
        IQueryHandler<GetEmailDeliveryQuery, EmailDeliveryDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetEmailDeliveryQuery(), cancellationToken);

        return result.IsSuccess
            ? TypedResults.Ok(new EmailDeliveryResponse(result.Value.Delivery, result.Value.SenderAddress, result.Value.SenderName, result.Value.Folder))
            : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<PagedResponse<EmailResponse>>, ProblemHttpResult>> ListAsync(
        [AsParameters] PagingParameters paging,
        IQueryHandler<ListEmailsQuery, PagedResult<EmailDetails>> handler,
        CancellationToken cancellationToken)
    {
        var request = paging.ToListRequest();
        if (request.IsFailure)
        {
            return request.Error!.ToProblem();
        }

        var result = await handler.HandleAsync(new ListEmailsQuery(request.Value), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(result.Value.ToResponse(ToResponse)) : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<EmailResponse>, ProblemHttpResult>> SendTestAsync(
        ICommandHandler<SendTestEmailCommand, EmailDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SendTestEmailCommand(), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : result.Error!.ToProblem();
    }

    private static async Task<Results<Ok<EmailResponse>, ProblemHttpResult>> SendAgainAsync(
        Guid id,
        ICommandHandler<SendEmailAgainCommand, EmailDetails> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SendEmailAgainCommand(EmailMessageId.From(id)), cancellationToken);

        return result.IsSuccess ? TypedResults.Ok(ToResponse(result.Value)) : result.Error!.ToProblem();
    }
}
