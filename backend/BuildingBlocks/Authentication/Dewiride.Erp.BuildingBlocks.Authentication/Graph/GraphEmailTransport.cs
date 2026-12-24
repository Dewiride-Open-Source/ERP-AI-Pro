using System.Net;
using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dewiride.Erp.BuildingBlocks.Email;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.Extensions.Logging;
using Microsoft.Identity.Abstractions;

namespace Dewiride.Erp.BuildingBlocks.Authentication.Graph;

// Sends from the ERP's own mailbox with the application's token. The right to send as that address, and as no other, is a role of
// Exchange Online (docs/operations/runbooks/email.md), so a refusal and an unknown mailbox are settings of Microsoft 365 that hold
// up every email until someone puts them right, and the email may be tried again as it may while Graph is unreachable or busy; an
// answer about the email itself, its addresses or its size, is final. Graph answers 202 once it has taken an email, which says
// nothing about its arrival, and an email whose answer was lost may have been taken, so it can arrive twice. The name people see is
// the mailbox's own display name. The mailbox is told to keep no copy in its Sent Items, because the ERP deletes the text of an
// email once it is sent. The logs name the email by its id, the status and the error code only.
internal sealed partial class GraphEmailTransport(
    HttpClient client,
    IAuthorizationHeaderProvider authorizationHeaders,
    ILogger<GraphEmailTransport> logger) : IEmailTransport
{
    // Up to 4 MB travel in one request, more than a slow line sends within the limits of the other clients; two minutes is what the
    // sending job allows an attempt.
    public static readonly TimeSpan RequestLimit = TimeSpan.FromSeconds(90);

    private const string Operation = "sending of an email";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public EmailDelivery Delivery => EmailDelivery.Microsoft365;

    public async Task<Result> SendAsync(OutgoingEmail email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);

        var authorization = await GraphApplicationToken
            .AcquireAsync(authorizationHeaders, logger, Operation, EmailErrors.SenderRefused, EmailErrors.ServiceUnavailable, cancellationToken)
            .ConfigureAwait(false);
        if (authorization.IsFailure)
        {
            return authorization.Error!;
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, SendPath(email.Sender.Address)) { Content = ContentOf(email) };
        request.Headers.Authorization = authorization.Value;
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false);

            return response.IsSuccessStatusCode ? Result.Success() : await RefusalAsync(email.Id, response, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (GraphFaults.IsUnreachable(exception, cancellationToken))
        {
            LogUnreachable(logger, exception, email.Id.Value);
            return EmailErrors.ServiceUnavailable;
        }
    }

    internal static string SendPath(string mailbox) => $"users/{Uri.EscapeDataString(mailbox)}/sendMail";

    private static ByteArrayContent ContentOf(OutgoingEmail email)
    {
        var message = new GraphMessage(
            email.Subject,
            new GraphBody("HTML", email.Html),
            [.. email.Recipients.Select(recipient => new GraphRecipient(new GraphAddress(recipient.Address, recipient.Name)))],
            [.. email.Attachments.Select(attachment => new GraphFile(attachment.FileName, attachment.ContentType, attachment.Content))]);
        var content = new ByteArrayContent(JsonSerializer.SerializeToUtf8Bytes(new SendMailRequest(message, SaveToSentItems: false), Json));
        content.Headers.ContentType = new MediaTypeHeaderValue(MediaTypeNames.Application.Json);

        return content;
    }

    private async Task<Result> RefusalAsync(EmailMessageId id, HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var status = (int)response.StatusCode;
        var code = await GraphFaults.CodeOfAsync(response, cancellationToken).ConfigureAwait(false);
        if (GraphFaults.IsUnavailable(response.StatusCode))
        {
            LogUnavailable(logger, id.Value, status, code);
            return EmailErrors.ServiceUnavailable;
        }

        LogRefused(logger, id.Value, status, code);

        return response.StatusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden => EmailErrors.SenderRefused,
            HttpStatusCode.NotFound => EmailErrors.SenderUnknown,
            HttpStatusCode.RequestEntityTooLarge => EmailErrors.TooLarge,
            _ => EmailErrors.Rejected,
        };
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Microsoft Graph refused the email {EmailId} with {StatusCode} {GraphErrorCode}")]
    private static partial void LogRefused(ILogger logger, Guid emailId, int statusCode, string? graphErrorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Microsoft Graph could not take the email {EmailId}: {StatusCode} {GraphErrorCode}")]
    private static partial void LogUnavailable(ILogger logger, Guid emailId, int statusCode, string? graphErrorCode);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Microsoft Graph could not be reached for the email {EmailId}")]
    private static partial void LogUnreachable(ILogger logger, Exception exception, Guid emailId);

    private sealed record SendMailRequest(GraphMessage Message, bool SaveToSentItems);

    private sealed record GraphMessage(string Subject, GraphBody Body, IReadOnlyList<GraphRecipient> ToRecipients, IReadOnlyList<GraphFile> Attachments);

    private sealed record GraphBody(string ContentType, string Content);

    private sealed record GraphRecipient(GraphAddress EmailAddress);

    private sealed record GraphAddress(string Address, string Name);

    private sealed record GraphFile(string Name, string ContentType, ReadOnlyMemory<byte> ContentBytes)
    {
        [JsonPropertyName("@odata.type")]
        [JsonPropertyOrder(-1)]
        public string Type { get; } = "#microsoft.graph.fileAttachment";
    }
}
