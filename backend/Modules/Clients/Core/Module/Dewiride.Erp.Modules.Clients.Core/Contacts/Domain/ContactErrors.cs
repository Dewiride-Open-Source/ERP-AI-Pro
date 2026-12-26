using Dewiride.Erp.BuildingBlocks.Kernel.Results;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;

internal static class ContactErrors
{
    public const string VersionMember = "Version";

    public static readonly Error NameRequired = Field("contact.name-required", nameof(Contact.Name), "The name of the contact must not be empty.");

    public static readonly Error NameTooLong = Field("contact.name-too-long", nameof(Contact.Name), $"The name of a contact has at most {ContactProfile.NameMaxLength} characters.");

    public static readonly Error JobTitleTooLong = Field("contact.job-title-too-long", nameof(Contact.JobTitle), $"A job title has at most {ContactProfile.JobTitleMaxLength} characters.");

    public static readonly Error WorkEmailInvalid = Field("contact.work-email-invalid", nameof(Contact.WorkEmail), "The work email is one email address.");

    public static readonly Error PhoneNumberInvalid = Field("contact.phone-number-invalid", nameof(Contact.PhoneNumber), "The phone number is an international number starting with + and its country code, or an Indian number of ten digits with its area code.");

    public static readonly Error EmailOrPhoneRequired = Field("contact.email-or-phone-required", nameof(Contact.PhoneNumber), "A contact has a work email or a phone number, or both.");

    public static readonly Error VersionInvalid = Field("contact.version-invalid", VersionMember, "The version is not one the API issued for a contact.");

    public static readonly Error NotFound = Error.NotFound("contact.not-found", "No contact of this client has this id.");

    public static Error WorkEmailTaken(string name) => Error.Conflict("contact.work-email-taken", $"The contact {name} of this client already has this email.");

    private static Error Field(string code, string member, string message) =>
        Error.Validation(code, message, new Dictionary<string, string[]>(StringComparer.Ordinal) { [member] = [message] });
}
