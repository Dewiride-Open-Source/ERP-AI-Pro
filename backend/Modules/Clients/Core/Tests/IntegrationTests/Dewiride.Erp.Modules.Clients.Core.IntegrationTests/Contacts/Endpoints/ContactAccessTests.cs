using System.Net;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Testing.Authorization;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;

public sealed class ContactAccessTests(ClientsHost host) : IClassFixture<ClientsHost>
{
    [Theory]
    [InlineData("GET", "", CorePermissions.ReadClients)]
    [InlineData("GET", "/{contactId:guid}", CorePermissions.ReadClients)]
    [InlineData("POST", "", CorePermissions.ChangeClients)]
    [InlineData("PUT", "/{contactId:guid}", CorePermissions.ChangeClients)]
    [InlineData("DELETE", "/{contactId:guid}", CorePermissions.ChangeClients)]
    public void Route_OfEachUseCase_RequiresThePermissionOfTheClient(string method, string suffix, string permission)
    {
        Assert.Equal(permission, RoutePermissions.Of(host.Factory.Services, method, $"{ClientsApi.Route}/{{id:guid}}/contacts{suffix}"));
    }

    [Theory]
    [InlineData]
    [InlineData("hr")]
    public async Task EveryRoute_AsAnEmployeeOrHr_Returns403(params string[] roles)
    {
        using var administrator = host.Administrator();
        var clientId = await ContactsApi.ClientAsync(administrator);
        var created = await ContactsApi.CreateAsync(administrator, clientId, new ContactBody());
        using var person = await host.SignInAsync(roles);

        using var listed = await person.GetAsync(ContactsApi.Path(clientId), TestContext.Current.CancellationToken);
        using var read = await ContactsApi.GetAsync(person, clientId, created.Id);

        await ClientsApi.AssertProblemAsync(listed, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(read, HttpStatusCode.Forbidden, "request.forbidden");
        await AssertMayNotAddOrChangeAsync(person, clientId, created);
    }

    [Fact]
    public async Task Contacts_AsAManager_AreReadButNeverAddedOrChanged()
    {
        using var administrator = host.Administrator();
        var clientId = await ContactsApi.ClientAsync(administrator);
        var created = await ContactsApi.CreateAsync(administrator, clientId, new ContactBody());
        using var manager = await host.SignInAsync("manager");

        var listed = await ContactsApi.ListAsync(manager, clientId);
        using var read = await ContactsApi.GetAsync(manager, clientId, created.Id);

        ContactsApi.AssertSame(created, Assert.Single(listed.Items));
        ContactsApi.AssertSame(created, await ClientsApi.ReadAsync<ContactResponse>(read));
        await AssertMayNotAddOrChangeAsync(manager, clientId, created);
    }

    [Fact]
    public async Task Contacts_AsFinance_AreAddedReadChangedAndDeleted()
    {
        using var finance = await host.SignInAsync("finance");
        var clientId = await ContactsApi.ClientAsync(finance);
        var body = new ContactBody();

        var created = await ContactsApi.CreateAsync(finance, clientId, body);
        using var changed = await ContactsApi.ChangeAsync(finance, clientId, created.Id, body with { JobTitle = "Director" }, created.Version);
        using var deleted = await ContactsApi.DeleteAsync(finance, clientId, created.Id);

        Assert.Equal("Director", (await ClientsApi.ReadAsync<ContactResponse>(changed)).JobTitle);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty((await ContactsApi.ListAsync(finance, clientId)).Items);
    }

    private static async Task AssertMayNotAddOrChangeAsync(HttpClient person, Guid clientId, ContactResponse contact)
    {
        using var added = await ContactsApi.PostAsync(person, clientId, new ContactBody());
        using var changed = await ContactsApi.ChangeAsync(person, clientId, contact.Id, new ContactBody(), contact.Version);
        using var deleted = await ContactsApi.DeleteAsync(person, clientId, contact.Id);

        await ClientsApi.AssertProblemAsync(added, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(changed, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(deleted, HttpStatusCode.Forbidden, "request.forbidden");
    }
}
