using Dewiride.Erp.BuildingBlocks.Kernel.Domain;
using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;

// A person the company reaches at one client. Somebody who works for two clients is a contact of each, because the job title,
// the email and what the person is asked about belong to the one client.
internal sealed class Contact : AggregateRoot<ContactId>, IAuditable, ISoftDeletable, IVersioned
{
    private List<ContactTopic> _contactFor = [];

    private Contact(ContactId id)
        : base(id)
    {
    }

    public ClientId ClientId { get; private set; }

    public string Name { get; private set; } = string.Empty;

    public string? JobTitle { get; private set; }

    public IReadOnlyList<ContactTopic> ContactFor => _contactFor;

    public string? WorkEmail { get; private set; }

    public string? PhoneNumber { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset? ModifiedAt { get; private set; }

    public Guid? ModifiedBy { get; private set; }

    public bool IsDeleted { get; private set; }

    public DateTimeOffset? DeletedAt { get; private set; }

    public Guid? DeletedBy { get; private set; }

    public byte[] RowVersion { get; private set; } = [];

    public static Contact Create(ClientId client, ContactProfile profile)
    {
        var contact = new Contact(ContactId.Create()) { ClientId = client };
        contact.Describe(profile);

        return contact;
    }

    public void Describe(ContactProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        Name = profile.Name;
        JobTitle = profile.JobTitle;
        _contactFor = [.. profile.ContactFor];
        WorkEmail = profile.WorkEmail;
        PhoneNumber = profile.PhoneNumber;
    }
}
