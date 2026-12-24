using Dewiride.Erp.BuildingBlocks.Email.Log;

namespace Dewiride.Erp.Modules.Platform.Email.Messages.Endpoints.Responses;

/// <summary>An email the ERP was asked to send, without its text, and where it stands.</summary>
/// <param name="Id">Identifier of the email.</param>
/// <param name="Kind">What the email is about, three lower-case segments such as platform.approvals.daily-reminder.</param>
/// <param name="Recipients">The people the email goes to.</param>
/// <param name="Subject">Subject of the email.</param>
/// <param name="AttachmentCount">Number of files attached to the email.</param>
/// <param name="QueuedAt">UTC time the ERP was asked to send the email.</param>
/// <param name="State">Where the email stands: it waits to be sent or to be tried again, was sent, or could not be sent.</param>
/// <param name="SentAt">UTC time the mail service took the email; null until then.</param>
/// <param name="NextTryAt">UTC time the ERP tries the email again after a try that failed; null for an email that waits for its first try, was sent or could not be sent.</param>
/// <param name="ProblemCode">Code of the reason the latest try failed, such as email.service-unavailable; null for an email that was sent and while no try has failed.</param>
/// <param name="ProblemMessage">Why the latest try failed, written for an administrator; null when ProblemCode is null.</param>
internal sealed record EmailResponse(
    Guid Id,
    string Kind,
    IReadOnlyList<EmailRecipientResponse> Recipients,
    string Subject,
    int AttachmentCount,
    DateTimeOffset QueuedAt,
    EmailState State,
    DateTimeOffset? SentAt,
    DateTimeOffset? NextTryAt,
    string? ProblemCode,
    string? ProblemMessage);
