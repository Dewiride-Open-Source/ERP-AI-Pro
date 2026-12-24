using Dewiride.Erp.BuildingBlocks.Email.Domain;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.Email.Log;

public sealed record EmailDetails(
    EmailMessageId Id,
    string Kind,
    IReadOnlyList<EmailRecipient> Recipients,
    string Subject,
    int AttachmentCount,
    DateTimeOffset QueuedAt,
    EmailState State,
    DateTimeOffset? SentAt,
    DateTimeOffset? NextTryAt,
    Error? Problem);
