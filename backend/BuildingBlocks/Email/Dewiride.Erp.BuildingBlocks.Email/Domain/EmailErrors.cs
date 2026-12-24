using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.BuildingBlocks.Email.Domain;

public static class EmailErrors
{
    public static readonly Error NotSetUp = Error.Failure("email.not-set-up", "The ERP is not set up to send emails.");

    public static readonly Error NotFound = Error.NotFound("email.not-found", "No email has this id.");

    public static readonly Error RecipientInvalid = Error.Failure("email.recipient-invalid", "Someone this email goes to has no valid email address.");

    public static readonly Error AttachmentMissing = Error.Failure("email.attachment-missing", "A file attached to this email no longer exists or cannot be opened.");

    public static readonly Error AttachmentsTooLarge = Error.Failure("email.attachments-too-large", "The files attached to an email may be at most 3 MB together.");

    public static readonly Error NotResendable = Error.Conflict("email.not-resendable", "Only an email that could not be sent can be sent again.");

    public static readonly Error Stopped = Error.Failure("email.stopped", "An administrator stopped this email on the Background jobs page.");

    public static readonly Error ServiceUnavailable = Error.Unavailable("email.service-unavailable", "Microsoft 365 could not be reached or could not take the email.");

    public static readonly Error SenderRefused = Error.Unavailable("email.sender-refused", "Microsoft 365 does not let the ERP send from its email address.");

    public static readonly Error SenderUnknown = Error.Unavailable("email.sender-unknown", "Microsoft 365 has no mailbox with the ERP's email address.");

    public static readonly Error Rejected = Error.Failure("email.rejected", "Microsoft 365 did not accept this email. One of its addresses may be wrong.");

    public static readonly Error TooLarge = Error.Failure("email.too-large", "Microsoft 365 did not accept this email because it is too large.");
}
