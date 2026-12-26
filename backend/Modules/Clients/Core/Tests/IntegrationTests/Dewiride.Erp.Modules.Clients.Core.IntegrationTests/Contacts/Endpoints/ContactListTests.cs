using System.Net;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;

public sealed class ContactListTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task List_ContactsOfAClient_AnswersThemByNameAPageAtATimeAndNoOtherClients()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        foreach (var name in new[] { "Rahul Shah", "Asha Rao", "Priya Nair" })
        {
            await ContactsApi.CreateAsync(client, clientId, new ContactBody { Name = name });
        }

        await ContactsApi.CreateAsync(client, await ContactsApi.ClientAsync(client), new ContactBody { Name = "Somebody else" });

        var all = await ContactsApi.ListAsync(client, clientId);
        var second = await ContactsApi.ListAsync(client, clientId, "?page=2&pageSize=2");
        var backwards = await ContactsApi.ListAsync(client, clientId, "?sort=name:desc");

        Assert.Equal(["Asha Rao", "Priya Nair", "Rahul Shah"], all.Items.Select(contact => contact.Name));
        Assert.Equal((3L, 2), (second.TotalCount, second.TotalPages));
        Assert.Equal("Rahul Shah", Assert.Single(second.Items).Name);
        Assert.Equal(["Rahul Shah", "Priya Nair", "Asha Rao"], backwards.Items.Select(contact => contact.Name));
    }

    [Fact]
    public async Task List_FilteredByPartOfAName_AnswersTheContactsThatHoldIt()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        await ContactsApi.CreateAsync(client, clientId, new ContactBody { Name = "Rahul Shah" });
        await ContactsApi.CreateAsync(client, clientId, new ContactBody { Name = "Priya Nair" });

        var found = await ContactsApi.ListAsync(client, clientId, $"?filter={ClientsApi.Filter("name:contains:nair")}");

        Assert.Equal("Priya Nair", Assert.Single(found.Items).Name);
    }

    [Theory]
    [InlineData("?sort=workEmail:asc", "query.invalid-field")]
    [InlineData("?filter=workEmail:eq:priya.nair@example.com", "query.invalid-field")]
    [InlineData("?pageSize=201", "query.invalid-page")]
    public async Task List_QueryOutsideTheAllowLists_AnswersTheQueryErrorCode(string query, string code)
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);

        using var response = await client.GetAsync(ContactsApi.Path(clientId, query), TestContext.Current.CancellationToken);

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, code);
    }

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}
