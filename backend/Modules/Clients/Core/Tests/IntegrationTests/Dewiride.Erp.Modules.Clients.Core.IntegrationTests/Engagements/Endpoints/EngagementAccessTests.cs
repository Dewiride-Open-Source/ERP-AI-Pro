using System.Net;
using Dewiride.Erp.Modules.Clients.Core.Contracts;
using Dewiride.Erp.Modules.Clients.Core.Engagements.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Shared;
using Dewiride.Erp.Testing.Authorization;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Engagements.Endpoints;

public sealed class EngagementAccessTests(ClientsHost host) : IClassFixture<ClientsHost>
{
    [Theory]
    [InlineData("GET", "", CorePermissions.ReadClients)]
    [InlineData("GET", "/{engagementId:guid}", CorePermissions.ReadClients)]
    [InlineData("POST", "", CorePermissions.ChangeClients)]
    [InlineData("PUT", "/{engagementId:guid}", CorePermissions.ChangeClients)]
    [InlineData("DELETE", "/{engagementId:guid}", CorePermissions.ChangeClients)]
    public void Route_OfEachUseCase_RequiresThePermissionOfTheClient(string method, string suffix, string permission)
    {
        Assert.Equal(permission, RoutePermissions.Of(host.Factory.Services, method, $"{ClientsApi.Route}/{{id:guid}}/engagements{suffix}"));
    }

    [Theory]
    [InlineData]
    [InlineData("hr")]
    public async Task EveryRoute_AsAnEmployeeOrHr_Returns403(params string[] roles)
    {
        var (clientId, engagement) = await AgreeAsync();
        using var person = await host.SignInAsync(roles);

        using var listed = await person.GetAsync(EngagementsApi.Path(clientId), TestContext.Current.CancellationToken);
        using var read = await EngagementsApi.GetAsync(person, clientId, engagement.Id);

        await ClientsApi.AssertProblemAsync(listed, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(read, HttpStatusCode.Forbidden, "request.forbidden");
        await AssertMayNotAddOrChangeAsync(person, clientId, engagement);
    }

    [Fact]
    public async Task Contract_AsAManager_IsReadWithItsAmountsButNeverAddedOrChanged()
    {
        var (clientId, engagement) = await AgreeAsync();
        using var manager = await host.SignInAsync("manager");

        var listed = Assert.Single((await EngagementsApi.ListAsync(manager, clientId)).Items);

        Assert.Equal((engagement.Id, engagement.Amount), (listed.Id, listed.Amount));
        EngagementsApi.AssertSame(engagement, await EngagementsApi.ReadAsync(manager, clientId, engagement.Id));
        await AssertMayNotAddOrChangeAsync(manager, clientId, engagement);
    }

    [Fact]
    public async Task Contract_AsFinance_IsAddedReadChangedAndDeleted()
    {
        using var administrator = host.Administrator();
        var person = await CompanyApi.RegisterPersonAsync(administrator, "Anita Rao", CompanyApi.UniqueWorkEmail());
        using var finance = await host.SignInAsync("finance");
        var clientId = await ContactsApi.ClientAsync(finance);
        var body = EngagementBody.FixedPrice(person.Id);

        var created = await EngagementsApi.CreateAsync(finance, clientId, body);
        var changed = await EngagementsApi.ChangeAsync(finance, clientId, created, body with { Name = "Website care" });
        using var deleted = await EngagementsApi.DeleteAsync(finance, clientId, created.Id);

        Assert.Equal(("Website care", "Anita Rao"), (changed.Name, changed.ResponsibleName));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty((await EngagementsApi.ListAsync(finance, clientId)).Items);
    }

    private async Task<(Guid ClientId, EngagementResponse Engagement)> AgreeAsync()
    {
        using var administrator = host.Administrator();
        var clientId = await ContactsApi.ClientAsync(administrator);
        var person = await CompanyApi.RegisterPersonAsync(administrator, "Anita Rao", CompanyApi.UniqueWorkEmail());

        return (clientId, await EngagementsApi.CreateAsync(administrator, clientId, EngagementBody.FixedPrice(person.Id)));
    }

    private static async Task AssertMayNotAddOrChangeAsync(HttpClient person, Guid clientId, EngagementResponse engagement)
    {
        var body = EngagementBody.FixedPrice(engagement.ResponsibleId);
        using var added = await EngagementsApi.PostAsync(person, clientId, body);
        using var changed = await EngagementsApi.PutAsync(person, clientId, engagement.Id, body, engagement.Version);
        using var deleted = await EngagementsApi.DeleteAsync(person, clientId, engagement.Id);

        await ClientsApi.AssertProblemAsync(added, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(changed, HttpStatusCode.Forbidden, "request.forbidden");
        await ClientsApi.AssertProblemAsync(deleted, HttpStatusCode.Forbidden, "request.forbidden");
    }
}
