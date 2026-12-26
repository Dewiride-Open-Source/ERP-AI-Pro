using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;

namespace Dewiride.Erp.Modules.Clients.Core.UnitTests.Contacts.Domain;

public sealed class ContactTests
{
    [Fact]
    public void Create_ClientAndProfile_IsAContactOfTheClientWithItsDetailsUnderAVersion7Id()
    {
        var client = ClientId.Create();
        var profile = ContactProfile.From(ContactEntries.Complete).Value;

        var contact = Contact.Create(client, profile);

        Assert.Equal(7, contact.Id.Value.Version);
        Assert.Equal(client, contact.ClientId);
        AssertDescribes(profile, contact);
    }

    [Fact]
    public void Describe_AnotherProfile_ReplacesEveryDetailAndKeepsTheClient()
    {
        var client = ClientId.Create();
        var contact = Contact.Create(client, ContactProfile.From(ContactEntries.Complete).Value);
        var profile = ContactProfile.From(new ContactEntry("Rahul Shah", JobTitle: null, [ContactTopic.Work], WorkEmail: null, "+1 206 555 0100")).Value;

        contact.Describe(profile);

        Assert.Equal(client, contact.ClientId);
        AssertDescribes(profile, contact);
    }

    private static void AssertDescribes(ContactProfile profile, Contact contact)
    {
        foreach (var expected in typeof(ContactProfile).GetProperties())
        {
            var actual = typeof(Contact).GetProperty(expected.Name);
            Assert.NotNull(actual);
            Assert.Equal(expected.GetValue(profile), actual.GetValue(contact));
        }
    }
}
