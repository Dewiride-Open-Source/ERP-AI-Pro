using Dewiride.Erp.Modules.Clients.Core.Clients.Domain;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Domain;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.Persistence;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;
using Microsoft.EntityFrameworkCore;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Persistence;

public sealed class ContactEmailIndexTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    // A save through the API finds the other contact under a lock first; the index refuses the second one whatever writes it.
    [Fact]
    public async Task Save_TwoContactsOfOneClientWithOneEmail_IsRefusedByTheDatabase()
    {
        using var administrator = factory.CreateClient().AsUser(TestUsers.Administrator);
        var client = ClientId.From(await ContactsApi.ClientAsync(administrator));
        var email = ContactBody.UniqueEmail();
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
        context.Contacts.AddRange(ContactOf(client, "Priya Nair", email), ContactOf(client, "Rahul Shah", email));

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Save_ContactsWithoutAnEmail_AreAsManyAsTheClientHas()
    {
        using var administrator = factory.CreateClient().AsUser(TestUsers.Administrator);
        var client = ClientId.From(await ContactsApi.ClientAsync(administrator));
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<CoreDbContext>();
        context.Contacts.AddRange(ContactOf(client, "Priya Nair", workEmail: null), ContactOf(client, "Rahul Shah", workEmail: null));

        await context.SaveChangesAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, await context.Contacts.CountAsync(c => c.ClientId == client, TestContext.Current.CancellationToken));
    }

    private static Contact ContactOf(ClientId client, string name, string? workEmail) =>
        Contact.Create(client, ContactProfile.From(new ContactEntry(name, JobTitle: null, [], workEmail, "+919876543210")).Value);
}
