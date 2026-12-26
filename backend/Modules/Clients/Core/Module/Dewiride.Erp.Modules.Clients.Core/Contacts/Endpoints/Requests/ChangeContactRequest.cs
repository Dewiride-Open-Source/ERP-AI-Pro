using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Application;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Contacts;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints.Requests;

public sealed record ChangeContactRequest(
    [property: Description("Name of the person.")]
    [property: Required]
    [property: StringLength(ContactLimits.NameMaxLength)]
    string? Name,
    [property: Description("Job title of the person at the client.")]
    [property: StringLength(ContactLimits.JobTitleMaxLength)]
    string? JobTitle,
    [property: Description("What the company turns to the person for: invoices for invoices and their payment, work for the work itself, agreements for signing agreements; a general contact when absent or empty.")]
    [property: MaxLength(ContactLimits.PurposesMaxCount)]
    IReadOnlyList<ContactPurpose>? ContactFor,
    [property: Description("Work email of the person, which no other contact of the client has.")]
    [property: StringLength(ContactLimits.EmailMaxLength)]
    string? WorkEmail,
    [property: Description("Phone number: an international number starting with + and its country code, or an Indian number of ten digits with its area code; a contact has an email or a phone number, or both.")]
    [property: StringLength(ContactLimits.NumberInputMaxLength)]
    string? PhoneNumber,
    [property: Description("Version of the contact the change was made from, as the API last returned it.")]
    [property: Required]
    [property: StringLength(ContactLimits.VersionMaxLength)]
    string? Version);
