using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Persistence;
using Dewiride.Erp.BuildingBlocks.Jobs.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.BuildingBlocks.Email.Domain;

// An email the ERP was asked to send, saved in the transaction of the change it tells about and kept, once sent, without its
// text, as the record that it was. Whether it waits or failed is read from its job run, so nothing here can disagree with the
// run. The relay and the sending job mark it, so it is neither audited nor append-only.
[EntityTypeConfiguration(typeof(EmailMessageConfiguration))]
public sealed class EmailMessage
{
    public const int SubjectMaxLength = 255;

    internal EmailMessage(
        EmailMessageId id,
        string kind,
        string key,
        IEnumerable<EmailRecipient> recipients,
        string subject,
        string html,
        IEnumerable<AttachmentId> attachments,
        DateTimeOffset queuedAt)
    {
        Id = id;
        Kind = kind;
        Key = key;
        Recipients = [.. recipients];
        Subject = subject;
        Html = html;
        Attachments = [.. attachments];
        QueuedAt = queuedAt;
    }

    private EmailMessage()
    {
    }

    public EmailMessageId Id { get; private set; }

    public string Kind { get; private set; } = string.Empty;

    public string Key { get; private set; } = string.Empty;

    public List<EmailRecipient> Recipients { get; private set; } = [];

    public string Subject { get; private set; } = string.Empty;

    public string? Html { get; private set; }

    public List<AttachmentId> Attachments { get; private set; } = [];

    public DateTimeOffset QueuedAt { get; private set; }

    public JobRunId? RunId { get; private set; }

    public DateTimeOffset? SentAt { get; private set; }
}
