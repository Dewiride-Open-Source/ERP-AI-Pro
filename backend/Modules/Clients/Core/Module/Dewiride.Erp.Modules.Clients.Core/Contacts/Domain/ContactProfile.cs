using Dewiride.Erp.BuildingBlocks.Kernel.Contact;
using Dewiride.Erp.BuildingBlocks.Kernel.Results;
using Dewiride.Erp.Modules.Clients.Core.Shared.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;

// What a person entered of a contact, tidied, with an email or a phone number the company reaches them at.
internal sealed record ContactProfile
{
    public const int NameMaxLength = 100;

    public const int JobTitleMaxLength = 100;

    private ContactProfile()
    {
    }

    public required string Name { get; init; }

    public required string? JobTitle { get; init; }

    public required IReadOnlyList<ContactTopic> ContactFor { get; init; }

    public required string? WorkEmail { get; init; }

    public required string? PhoneNumber { get; init; }

    public static Result<ContactProfile> From(ContactEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        if (EnteredText.OneLine(entry.Name) is not { } name)
        {
            return ContactErrors.NameRequired;
        }

        if (name.Length > NameMaxLength)
        {
            return ContactErrors.NameTooLong;
        }

        var jobTitle = EnteredText.OneLine(entry.JobTitle);
        if (jobTitle?.Length > JobTitleMaxLength)
        {
            return ContactErrors.JobTitleTooLong;
        }

        var workEmail = EnteredText.Trimmed(entry.WorkEmail);
        if (workEmail is not null && !EmailAddresses.IsWellFormed(workEmail))
        {
            return ContactErrors.WorkEmailInvalid;
        }

        string? phoneNumber = null;
        if (EnteredText.Trimmed(entry.PhoneNumber) is { } typed && !PhoneNumbers.TryNormalise(typed, landlines: true, out phoneNumber))
        {
            return ContactErrors.PhoneNumberInvalid;
        }

        if (workEmail is null && phoneNumber is null)
        {
            return ContactErrors.EmailOrPhoneRequired;
        }

        return new ContactProfile
        {
            Name = name,
            JobTitle = jobTitle,
            ContactFor = [.. entry.ContactFor.Distinct().Order()],
            WorkEmail = workEmail,
            PhoneNumber = phoneNumber,
        };
    }
}
