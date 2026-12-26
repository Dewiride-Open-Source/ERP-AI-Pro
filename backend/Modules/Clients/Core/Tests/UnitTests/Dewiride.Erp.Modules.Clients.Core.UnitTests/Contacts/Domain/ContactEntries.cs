using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Contacts.Domain;

internal static class ContactEntries
{
    public static ContactEntry Complete { get; } = new(
        Name: "Priya Nair",
        JobTitle: "Head of Finance",
        ContactFor: [ContactTopic.Invoices, ContactTopic.Agreements],
        WorkEmail: "priya.nair@example.com",
        PhoneNumber: "98765 43210");
}
