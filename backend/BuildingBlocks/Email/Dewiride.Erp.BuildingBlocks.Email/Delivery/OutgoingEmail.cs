using Dewiride.Erp.BuildingBlocks.Email.Domain;

namespace Dewiride.Erp.BuildingBlocks.Email.Delivery;

public sealed record OutgoingEmail(
    EmailMessageId Id,
    EmailSender Sender,
    IReadOnlyList<EmailRecipient> Recipients,
    string Subject,
    string Html,
    IReadOnlyList<OutgoingAttachment> Attachments);
