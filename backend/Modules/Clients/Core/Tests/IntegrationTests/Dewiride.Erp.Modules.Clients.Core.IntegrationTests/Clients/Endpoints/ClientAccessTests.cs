using System.Net;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Dewiride.Erp.Testing.Authorization;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

public sealed class ClientAccessTests(ClientsHost host) : IClassFixture<ClientsHost>
{
    [Theory]
    [InlineData("GET", "", CorePermissions.ReadClients)]
    [InlineData("GET", "/{id:guid}", CorePermissions.ReadClients)]
    [InlineData("POST", "", CorePermissions.CreateClients)]
    [InlineData("POST", "/imports", CorePermissions.CreateClients)]
    [InlineData("POST", "/imports/check", CorePermissions.CreateClients)]
    [InlineData("PUT", "/{id:guid}", CorePermissions.ChangeClients)]
    [InlineData("PUT", "/{id:guid}/status", CorePermissions.ChangeClients)]
    [InlineData("DELETE", "/{id:guid}", CorePermissions.ChangeClients)]
    public void Route_OfEachUseCase_RequiresItsOwnPermission(string method, string suffix, string permission)
    {
        Assert.Equal(permission, RoutePermissions.Of(host.Factory.Services, method, ClientsApi.Route + suffix));
    }

    [Theory]
    [InlineData]
    [InlineData("hr")]
    public async Task EveryRoute_AsAnEmployeeOrHr_Returns403(params string[] roles)
    {
        using var administrator = host.Administrator();
        var body = ClientBody.Registered();
        var created = await ClientsApi.CreateAsync(administrator, body);
        using var person = await host.SignInAsync(roles);

        await AssertRefusedAsync(person, HttpMethod.Get, "");
        await AssertRefusedAsync(person, HttpMethod.Get, $"/{created.Id}");
        await AssertMayNotAddOrChangeAsync(person, created.Id, body, created.Version);
    }

    [Fact]
    public async Task Clients_AsAManager_AreReadButNeverAddedOrChanged()
    {
        using var administrator = host.Administrator();
        var body = ClientBody.Registered();
        var created = await ClientsApi.CreateAsync(administrator, body);
        using var manager = await host.SignInAsync("manager");

        var listed = await ClientsApi.ListAsync(manager, $"filter={ClientsApi.Filter($"text:contains:{created.LegalName}")}");
        using var read = await ClientsApi.GetAsync(manager, created.Id);

        Assert.Equal(created, Assert.Single(listed.Items));
        Assert.Equal(created, await ClientsApi.ReadAsync<ClientResponse>(read));
        await AssertMayNotAddOrChangeAsync(manager, created.Id, body, created.Version);
    }

    [Fact]
    public async Task Clients_AsFinance_AreAddedReadChangedAndDeleted()
    {
        using var finance = await host.SignInAsync("finance");
        var body = ClientBody.Registered();

        var created = await ClientsApi.CreateAsync(finance, body);
        using var checkedFile = await ClientsApi.CheckImportAsync(finance, body);
        using var imported = await ClientsApi.ImportAsync(finance, body);
        using var read = await ClientsApi.GetAsync(finance, created.Id);
        using var changed = await ClientsApi.ChangeAsync(finance, created.Id, body with { PaymentDays = 45 }, created.Version);
        var after = await ClientsApi.ReadAsync<ClientResponse>(changed);
        using var inactive = await ClientsApi.ChangeStatusAsync(finance, created.Id, "inactive", after.Version);
        using var deleted = await ClientsApi.DeleteAsync(finance, created.Id);

        Assert.Equal(HttpStatusCode.OK, checkedFile.StatusCode);
        Assert.Equal(new ImportedClientsResponse(0, 1), await ClientsApi.ReadAsync<ImportedClientsResponse>(imported));
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(45, after.PaymentDays);
        Assert.Equal(HttpStatusCode.OK, inactive.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    private static async Task AssertMayNotAddOrChangeAsync(HttpClient person, Guid id, ClientBody body, string version)
    {
        using var added = await ClientsApi.PostAsync(person, ClientBody.Registered());
        using var checkedFile = await ClientsApi.CheckImportAsync(person, ClientBody.Registered());
        using var imported = await ClientsApi.ImportAsync(person, ClientBody.Registered());
        using var changed = await ClientsApi.ChangeAsync(person, id, body, version);
        using var inactive = await ClientsApi.ChangeStatusAsync(person, id, "inactive", version);
        using var deleted = await ClientsApi.DeleteAsync(person, id);

        await ClientsApi.AssertProblemAsync(added, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(checkedFile, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(imported, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(changed, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(inactive, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(deleted, HttpStatusCode.Forbidden, "request.forbidden");
    }

    private static async Task AssertRefusedAsync(HttpClient person, HttpMethod method, string suffix)
    {
        using var request = new HttpRequestMessage(method, ClientsApi.Path(suffix));
        using var response = await person.SendAsync(request, TestContext.Current.CancellationToken);

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.Forbidden, "request.forbidden");
    }
}
