using Dewiride.Erp.BuildingBlocks.Attachments.Domain;
using Dewiride.Erp.BuildingBlocks.Email.Content;
using Dewiride.Erp.BuildingBlocks.Email.Domain;

namespace Dewiride.Erp.BuildingBlocks.Email.Queueing;

// The kind is a constant of the module that sends the email, under the module's permission prefix, such as
// finance.sales.invoice-issued. The key names the occasion among the emails of its kind and is built from ids and dates.
public sealed record EmailDraft(string Kind, string Key, IReadOnlyList<EmailRecipient> Recipients, string Subject, EmailContent Content)
{
    public const int MaxRecipients = 50;

    // Microsoft Graph takes a request of at most 4 MB, and a file grows by a third when it is written into one.
    public const long MaxAttachmentBytes = 3_000_000;

    public IReadOnlyList<AttachmentId> Attachments { get; init; } = [];

    internal void EnsureWellFormed()
    {
        if (!EmailKinds.IsWellFormed(Kind))
        {
            throw new ArgumentException($"The email kind '{Kind}' must be three lower-case kebab segments, <domain>.<module>.<kind>, of at most {EmailKinds.MaxLength} characters.");
        }

        if (!EmailKeys.IsWellFormed(Key))
        {
            throw new ArgumentException($"The key of a {Kind} email is 1 to {EmailKeys.MaxLength} letters, digits and the characters . _ : + -, built from ids and dates.");
        }

        ArgumentNullException.ThrowIfNull(Recipients);
        if (Recipients.Count is 0 or > MaxRecipients)
        {
            throw new ArgumentException($"A {Kind} email goes to {Recipients.Count} people; an email goes to 1 to {MaxRecipients}.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(Subject);
        ArgumentNullException.ThrowIfNull(Content);
        ArgumentException.ThrowIfNullOrWhiteSpace(Content.Area);
        ArgumentException.ThrowIfNullOrWhiteSpace(Content.Heading);
        ArgumentNullException.ThrowIfNull(Attachments);
    }
}
