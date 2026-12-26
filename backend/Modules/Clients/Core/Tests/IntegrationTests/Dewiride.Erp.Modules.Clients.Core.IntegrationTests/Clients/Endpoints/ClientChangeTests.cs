using System.Net;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Clients.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Clients;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;

public sealed class ClientChangeTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task Change_WithItsVersion_ReplacesTheDetailsAndRecordsOnlyWhatChanged()
    {
        using var client = Administrator();
        var body = ClientBody.Registered() with { TradeName = "Sahyadri" };
        var created = await ClientsApi.CreateAsync(client, body);

        using var response = await ClientsApi.ChangeAsync(client, created.Id, body with { TradeName = null, PaymentDays = 45 }, created.Version);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var changed = await ClientsApi.ReadAsync<ClientResponse>(response);
        Assert.NotEqual(created.Version, changed.Version);
        Assert.Equal(created with { TradeName = null, PaymentDays = 45, Version = changed.Version }, changed);
        var history = await ClientsApi.ChangesOfAsync(client, created.Id);
        Assert.Equal([ChangeOperation.Created, ChangeOperation.Updated], history.Select(change => change.Operation));
        Assert.All(history, change => Assert.Equal((ClientsApi.ChangeKey, created.LegalName, TestUsers.Administrator.ObjectId), (change.EntityType, change.SubjectName, change.ActorId)));
        Assert.Equal(
            [new RecordedValue("paymentDays", ChangeValueKind.Number, "30", "45"), new RecordedValue("tradeName", ChangeValueKind.Text, "Sahyadri", null)],
            history[1].Changes.OrderBy(value => value.Property, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Change_ToAnotherKind_LeavesNothingOfTheKindItWas()
    {
        using var client = Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered() with { Tan = "PNEA12345B" });

        using var response = await ClientsApi.ChangeAsync(client, created.Id, ClientBody.Overseas(), created.Version);

        var changed = await ClientsApi.ReadAsync<ClientResponse>(response);
        Assert.Equal((ClientKind.Overseas, "US", "USD"), (changed.Kind, changed.CountryCode, changed.Currency));
        Assert.Equal((null, null, null), (changed.Gstin, changed.StateCode, changed.Tan));
    }

    [Fact]
    public async Task Change_FromAVersionThatChangedSince_Returns409AndKeepsTheLaterChange()
    {
        using var client = Administrator();
        var body = ClientBody.Registered();
        var created = await ClientsApi.CreateAsync(client, body);
        using (var first = await ClientsApi.ChangeAsync(client, created.Id, body with { PaymentDays = 45 }, created.Version))
        {
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        }

        using var stale = await ClientsApi.ChangeAsync(client, created.Id, body with { PaymentDays = 60 }, created.Version);

        await ClientsApi.AssertProblemAsync(stale, HttpStatusCode.Conflict, "concurrency.conflict");
        using var current = await ClientsApi.GetAsync(client, created.Id);
        Assert.Equal(45, (await ClientsApi.ReadAsync<ClientResponse>(current)).PaymentDays);
    }

    [Fact]
    public async Task Change_ToTheGstinOfAnotherClient_Returns409()
    {
        using var client = Administrator();
        var body = ClientBody.Registered();
        var holder = await ClientsApi.CreateAsync(client, ClientBody.Registered());
        var created = await ClientsApi.CreateAsync(client, body);

        using var response = await ClientsApi.ChangeAsync(client, created.Id, body with { Gstin = holder.Gstin }, created.Version);

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.Conflict, "client.gstin-taken");
    }

    [Fact]
    public async Task Change_WithoutAKind_Returns400KeyedByKindAndKeepsTheClientAsItWas()
    {
        using var client = Administrator();
        var body = ClientBody.Registered();
        var created = await ClientsApi.CreateAsync(client, body);
        var change = ClientsApi.JsonOf(body with { PaymentDays = 45 });
        change.Remove("kind");
        change["version"] = created.Version;

        using var response = await client.PutAsJsonAsync(ClientsApi.Path($"/{created.Id}"), change, ClientsApi.Json, TestContext.Current.CancellationToken);

        await ClientsApi.AssertInvalidAsync(response, "request.invalid", "kind");
        using var current = await ClientsApi.GetAsync(client, created.Id);
        Assert.Equal(created, await ClientsApi.ReadAsync<ClientResponse>(current));
    }

    [Fact]
    public async Task ChangeStatus_WithoutAStatus_Returns400KeyedByStatusAndKeepsTheClientAsItWas()
    {
        using var client = Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());

        using var response = await client.PutAsJsonAsync(ClientsApi.Path($"/{created.Id}/status"), new { version = created.Version }, ClientsApi.Json, TestContext.Current.CancellationToken);

        await ClientsApi.AssertInvalidAsync(response, "request.invalid", "status");
        using var current = await ClientsApi.GetAsync(client, created.Id);
        Assert.Equal(created, await ClientsApi.ReadAsync<ClientResponse>(current));
    }

    [Fact]
    public async Task ChangeStatus_OfAClient_MakesItInactiveAndActiveAgain()
    {
        using var client = Administrator();
        var created = await ClientsApi.CreateAsync(client, ClientBody.Registered());

        using var stopped = await ClientsApi.ChangeStatusAsync(client, created.Id, "inactive", created.Version);
        var inactive = await ClientsApi.ReadAsync<ClientResponse>(stopped);
        using var resumed = await ClientsApi.ChangeStatusAsync(client, created.Id, "active", inactive.Version);
        var active = await ClientsApi.ReadAsync<ClientResponse>(resumed);
        using var stale = await ClientsApi.ChangeStatusAsync(client, created.Id, "inactive", created.Version);

        Assert.Equal((ClientStatus.Inactive, ClientStatus.Active), (inactive.Status, active.Status));
        Assert.Equal(created with { Version = active.Version }, active);
        await ClientsApi.AssertProblemAsync(stale, HttpStatusCode.Conflict, "concurrency.conflict");
    }

    [Fact]
    public async Task Delete_Client_HidesItAndLetsItsGstinBeAddedAgain()
    {
        using var client = Administrator();
        var body = ClientBody.Registered();
        var created = await ClientsApi.CreateAsync(client, body);

        using var deleted = await ClientsApi.DeleteAsync(client, created.Id);
        using var found = await ClientsApi.GetAsync(client, created.Id);
        var again = await ClientsApi.CreateAsync(client, body);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await ClientsApi.AssertProblemAsync(found, HttpStatusCode.NotFound, "client.not-found");
        Assert.NotEqual(created.Id, again.Id);
        var history = await ClientsApi.ChangesOfAsync(client, created.Id);
        Assert.Equal([ChangeOperation.Created, ChangeOperation.Deleted], history.Select(change => change.Operation));
        Assert.All(history, change => Assert.Equal(created.LegalName, change.SubjectName));
    }

    [Fact]
    public async Task EveryChange_OfADeletedClient_Returns404NotFound()
    {
        using var client = Administrator();
        var body = ClientBody.Registered();
        var created = await ClientsApi.CreateAsync(client, body);
        using (var deleted = await ClientsApi.DeleteAsync(client, created.Id))
        {
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        }

        using var changed = await ClientsApi.ChangeAsync(client, created.Id, body, created.Version);
        using var inactive = await ClientsApi.ChangeStatusAsync(client, created.Id, "inactive", created.Version);
        using var deletedAgain = await ClientsApi.DeleteAsync(client, created.Id);

        await ClientsApi.AssertProblemAsync(changed, HttpStatusCode.NotFound, "client.not-found");
        await ClientsApi.AssertProblemAsync(inactive, HttpStatusCode.NotFound, "client.not-found");
        await ClientsApi.AssertProblemAsync(deletedAgain, HttpStatusCode.NotFound, "client.not-found");
    }

    [Fact]
    public async Task EveryChange_WithAVersionTheApiNeverIssued_Returns400KeyedByVersion()
    {
        using var client = Administrator();
        var body = ClientBody.Registered();
        var created = await ClientsApi.CreateAsync(client, body);

        using var changed = await ClientsApi.ChangeAsync(client, created.Id, body, "not a version");
        using var inactive = await ClientsApi.ChangeStatusAsync(client, created.Id, "inactive", "not a version");
        using var withheld = await ClientsApi.ChangeTaxDeductionAsync(client, created.Id, "nothing", "not a version");

        await ClientsApi.AssertInvalidAsync(changed, "client.version-invalid", "version");
        await ClientsApi.AssertInvalidAsync(inactive, "client.version-invalid", "version");
        await ClientsApi.AssertInvalidAsync(withheld, "client.version-invalid", "version");
    }

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}
