using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Contacts;

namespace Dewiride.Erp.Modules.Clients.Core.Contacts.Application;

internal static class ContactPurposes
{
    public static ContactTopic ToTopic(ContactPurpose purpose) => purpose switch
    {
        ContactPurpose.Invoices => ContactTopic.Invoices,
        ContactPurpose.Work => ContactTopic.Work,
        ContactPurpose.Agreements => ContactTopic.Agreements,
        _ => throw new ArgumentOutOfRangeException(nameof(purpose), purpose, null),
    };

    public static ContactPurpose ToPurpose(ContactTopic topic) => topic switch
    {
        ContactTopic.Invoices => ContactPurpose.Invoices,
        ContactTopic.Work => ContactPurpose.Work,
        ContactTopic.Agreements => ContactPurpose.Agreements,
        _ => throw new ArgumentOutOfRangeException(nameof(topic), topic, null),
    };
}
