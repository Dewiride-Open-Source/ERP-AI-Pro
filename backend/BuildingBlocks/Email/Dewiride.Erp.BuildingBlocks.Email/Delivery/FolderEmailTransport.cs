using System.Globalization;
using System.Net.Mail;
using System.Net.Mime;
using System.Text;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Microsoft.Extensions.Logging;

namespace Dewiride.Erp.BuildingBlocks.Email.Delivery;

// Writes each email as a file that a mail program opens, so local development sends nothing. System.Net.Mail names the file
// itself, so it writes into a folder of the email's own, and the file moves from there under a name that says when it was
// written and what it is about.
internal sealed partial class FolderEmailTransport(EmailFolder folder, TimeProvider timeProvider, ILogger<FolderEmailTransport> logger) : IEmailTransport
{
    private const int MaxSubjectLength = 80;

    private static readonly char[] InvalidCharacters = Path.GetInvalidFileNameChars();

    public EmailDelivery Delivery => EmailDelivery.Folder;

    public async Task<Result> SendAsync(OutgoingEmail email, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(email);

        var working = Directory.CreateDirectory(Path.Combine(folder.Path, $".{Guid.CreateVersion7():N}"));
        try
        {
            using (var message = Compose(email))
            using (var client = new SmtpClient { DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory, PickupDirectoryLocation = working.FullName })
            {
                await client.SendMailAsync(message, cancellationToken).ConfigureAwait(false);
            }

            working.GetFiles().Single().MoveTo(Path.Combine(folder.Path, FileName(email)), overwrite: true);
        }
        finally
        {
            working.Delete(recursive: true);
        }

        LogWritten(email.Id.Value, folder.Path);

        return Result.Success();
    }

    private static MailMessage Compose(OutgoingEmail email)
    {
        var message = new MailMessage
        {
            From = new MailAddress(email.Sender.Address, email.Sender.Name, Encoding.UTF8),
            Subject = email.Subject,
            SubjectEncoding = Encoding.UTF8,
            Body = email.Html,
            BodyEncoding = Encoding.UTF8,
            IsBodyHtml = true,
        };
        foreach (var recipient in email.Recipients)
        {
            message.To.Add(new MailAddress(recipient.Address, recipient.Name, Encoding.UTF8));
        }

        foreach (var attachment in email.Attachments)
        {
            message.Attachments.Add(new Attachment(new MemoryStream(attachment.Content.ToArray(), writable: false), new ContentType(attachment.ContentType) { Name = attachment.FileName }));
        }

        return message;
    }

    private string FileName(OutgoingEmail email)
    {
        var subject = new string([.. email.Subject.Select(character => Array.IndexOf(InvalidCharacters, character) >= 0 ? '-' : character)]);
        if (subject.Length > MaxSubjectLength)
        {
            subject = subject[..MaxSubjectLength];
        }

        var writtenAt = timeProvider.GetLocalNow().ToString("yyyy-MM-dd HH-mm-ss", CultureInfo.InvariantCulture);

        return $"{writtenAt} {subject.Trim(' ', '.')} {email.Id.Value.ToString("N")[^8..]}.eml";
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Wrote the email {EmailId} into {Folder}")]
    private partial void LogWritten(Guid emailId, string folder);
}
