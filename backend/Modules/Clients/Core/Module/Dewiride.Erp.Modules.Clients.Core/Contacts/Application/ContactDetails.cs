using Dewiride.Erp.BuildingBlocks.Persistence.Versioning;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Contacts;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application;

internal sealed record ContactDetails(
    Guid Id,
    string Name,
    string? JobTitle,
    IReadOnlyList<ContactPurpose> ContactFor,
    string? WorkEmail,
    string? PhoneNumber,
    string Version)
{
    public static ContactDetails From(Contact contact)
    {
        ArgumentNullException.ThrowIfNull(contact);

        return new(
            contact.Id.Value,
            contact.Name,
            contact.JobTitle,
            [.. contact.ContactFor.Select(ContactPurposes.ToPurpose)],
            contact.WorkEmail,
            contact.PhoneNumber,
            RecordVersion.Encode(contact.RowVersion));
    }
}
