using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Attachments.Service;
using Dewiride.Erp.BuildingBlocks.Email.Delivery;
using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs.Definitions;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Dewiride.Erp.BuildingBlocks.Email.Sending;

internal sealed partial class SendEmailJob(
    EmailDbContext context,
    IAttachmentService attachments,
    IEnumerable<IEmailTransport> transports,
    IOptions<EmailOptions> options,
    TimeProvider timeProvider,
    ILogger<SendEmailJob> logger) : IJob<EmailToSend>
{
    public static readonly JobDefinition Definition = new(
        "platform.email.send",
        "Send an email",
        "Sends one email the ERP has queued, trying again for about six hours while the mail service cannot take it.",
        new JobRetryPolicy(12, TimeSpan.FromMinutes(1), TimeSpan.FromHours(1)),
        TimeSpan.FromMinutes(2));

    public async Task<Result> RunAsync(EmailToSend payload, JobContext jobContext, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var id = EmailMessageId.From(payload.EmailId);
        var message = await context.Messages.AsNoTracking().SingleOrDefaultAsync(m => m.Id == id && m.SentAt == null, cancellationToken).ConfigureAwait(false);
        if (message?.Html is not { } html)
        {
            return Result.Success();
        }

        var settings = options.Value;
        if (settings.Delivery == EmailDelivery.None)
        {
            return EmailErrors.NotSetUp;
        }

        var files = await OpenAsync(message.Attachments, cancellationToken).ConfigureAwait(false);
        if (files.IsFailure)
        {
            return files.Error!;
        }

        var transport = transports.FirstOrDefault(candidate => candidate.Delivery == settings.Delivery)
            ?? throw new InvalidOperationException($"This host has no way to deliver an email by {settings.Delivery}.");
        var email = new OutgoingEmail(id, new EmailSender(settings.SenderName!, settings.SenderAddress!), message.Recipients, message.Subject, html, files.Value);
        var sent = await transport.SendAsync(email, cancellationToken).ConfigureAwait(false);
        if (sent.IsFailure)
        {
            return sent;
        }

        // The email has left, so its record is written even when the attempt is being stopped: a run without it would send it again.
        var sentAt = timeProvider.GetUtcNow();
        await context.Messages
            .Where(m => m.Id == id && m.SentAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(m => m.SentAt, sentAt).SetProperty(m => m.Html, (string?)null), CancellationToken.None)
            .ConfigureAwait(false);
        LogSent(message.Kind, id.Value, message.Recipients.Count, settings.Delivery);

        return Result.Success();
    }

    private async Task<Result<IReadOnlyList<OutgoingAttachment>>> OpenAsync(List<AttachmentId> ids, CancellationToken cancellationToken)
    {
        var files = new List<OutgoingAttachment>(ids.Count);
        foreach (var id in ids)
        {
            var opened = await attachments.OpenAsync(id, cancellationToken).ConfigureAwait(false);
            if (opened.IsFailure)
            {
                return EmailErrors.AttachmentMissing;
            }

            await using var file = opened.Value;
            using var content = new MemoryStream(checked((int)file.SizeBytes));
            await file.Content.CopyToAsync(content, cancellationToken).ConfigureAwait(false);
            files.Add(new OutgoingAttachment(file.FileName, file.ContentType, content.ToArray()));
        }

        return files;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Sent the {Kind} email {EmailId} to {Recipients} people by {Delivery}")]
    private partial void LogSent(string kind, Guid emailId, int recipients, EmailDelivery delivery);
}
