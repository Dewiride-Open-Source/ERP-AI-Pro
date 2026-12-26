using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Contacts;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application;

internal sealed record ContactInput(string? Name, string? JobTitle, IReadOnlyList<ContactPurpose> ContactFor, string? WorkEmail, string? PhoneNumber)
{
    public ContactEntry ToEntry() => new(Name, JobTitle, [.. ContactFor.Select(ContactPurposes.ToTopic)], WorkEmail, PhoneNumber);
}
