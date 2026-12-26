using System.Net;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Contacts;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;

public sealed class ContactChangeTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task Change_WithItsVersion_ReplacesTheDetailsAndRecordsOnlyWhatChanged()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();
        var created = await ContactsApi.CreateAsync(client, clientId, body);

        using var response = await ContactsApi.ChangeAsync(client, clientId, created.Id, body with { JobTitle = null, ContactFor = ["work", "invoices"] }, created.Version);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var changed = await ClientsApi.ReadAsync<ContactResponse>(response);
        Assert.NotEqual(created.Version, changed.Version);
        ContactsApi.AssertSame(created with { JobTitle = null, ContactFor = [ContactPurpose.Invoices, ContactPurpose.Work], Version = changed.Version }, changed);
        var history = await ContactChangesAsync(client, clientId);
        Assert.Equal([ChangeOperation.Created, ChangeOperation.Updated], history.Select(change => change.Operation));
        Assert.Equal(
            [
                new RecordedValue("contactFor", ChangeValueKind.List, """["invoices"]""", """["invoices","work"]"""),
                new RecordedValue("jobTitle", ChangeValueKind.Text, "Head of Finance", null),
            ],
            history[1].Changes.OrderBy(value => value.Property, StringComparer.Ordinal));
    }

    [Fact]
    public async Task Change_KeepingItsOwnEmailInCapitals_IsSaved()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();
        var created = await ContactsApi.CreateAsync(client, clientId, body);
        var capitals = body.WorkEmail!.ToUpperInvariant();

        using var response = await ContactsApi.ChangeAsync(client, clientId, created.Id, body with { WorkEmail = capitals }, created.Version);

        Assert.Equal(capitals, (await ClientsApi.ReadAsync<ContactResponse>(response)).WorkEmail);
    }

    [Fact]
    public async Task Change_ToTheEmailOfAnotherContact_Returns409()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var holder = await ContactsApi.CreateAsync(client, clientId, new ContactBody());
        var body = new ContactBody { Name = "Rahul Shah" };
        var created = await ContactsApi.CreateAsync(client, clientId, body);

        using var response = await ContactsApi.ChangeAsync(client, clientId, created.Id, body with { WorkEmail = holder.WorkEmail }, created.Version);

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.Conflict, "contact.work-email-taken");
        using var current = await ContactsApi.GetAsync(client, clientId, created.Id);
        ContactsApi.AssertSame(created, await ClientsApi.ReadAsync<ContactResponse>(current));
    }

    [Fact]
    public async Task Change_FromAVersionThatChangedSince_Returns409AndKeepsTheLaterChange()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();
        var created = await ContactsApi.CreateAsync(client, clientId, body);
        using (var first = await ContactsApi.ChangeAsync(client, clientId, created.Id, body with { JobTitle = "Director" }, created.Version))
        {
            Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        }

        using var stale = await ContactsApi.ChangeAsync(client, clientId, created.Id, body with { JobTitle = "Partner" }, created.Version);

        await ClientsApi.AssertProblemAsync(stale, HttpStatusCode.Conflict, "concurrency.conflict");
        using var current = await ContactsApi.GetAsync(client, clientId, created.Id);
        Assert.Equal("Director", (await ClientsApi.ReadAsync<ContactResponse>(current)).JobTitle);
    }

    [Fact]
    public async Task Change_WithAVersionTheApiNeverIssued_Returns400KeyedByVersion()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();
        var created = await ContactsApi.CreateAsync(client, clientId, body);

        using var response = await ContactsApi.ChangeAsync(client, clientId, created.Id, body, "not a version");

        await ClientsApi.AssertInvalidAsync(response, "contact.version-invalid", "version");
    }

    [Fact]
    public async Task Delete_Contact_HidesItLetsItsEmailBeAddedAgainAndKeepsItsNameInTheHistory()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();
        var created = await ContactsApi.CreateAsync(client, clientId, body);

        using var deleted = await ContactsApi.DeleteAsync(client, clientId, created.Id);
        using var found = await ContactsApi.GetAsync(client, clientId, created.Id);
        var history = await ContactChangesAsync(client, clientId);
        var again = await ContactsApi.CreateAsync(client, clientId, body);

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        await ClientsApi.AssertProblemAsync(found, HttpStatusCode.NotFound, "contact.not-found");
        Assert.Equal([ChangeOperation.Created, ChangeOperation.Deleted], history.Select(change => change.Operation));
        Assert.All(history, change => Assert.Equal((created.Id, "Priya Nair", ClientsApi.ChangeKey), (change.EntityId, change.EntityName, change.SubjectType)));
        Assert.Equal(again.Id, Assert.Single((await ContactsApi.ListAsync(client, clientId)).Items).Id);
    }

    [Fact]
    public async Task EveryUseCase_OfAContactOfAnotherClientOrADeletedOne_Returns404NotFound()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var otherClientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();
        var kept = await ContactsApi.CreateAsync(client, clientId, body);
        var gone = await ContactsApi.CreateAsync(client, clientId, new ContactBody { Name = "Rahul Shah" });
        using (var deleted = await ContactsApi.DeleteAsync(client, clientId, gone.Id))
        {
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        }

        foreach (var (owner, contact) in new[] { (otherClientId, kept), (clientId, gone) })
        {
            using var found = await ContactsApi.GetAsync(client, owner, contact.Id);
            using var changed = await ContactsApi.ChangeAsync(client, owner, contact.Id, body, contact.Version);
            using var deleted = await ContactsApi.DeleteAsync(client, owner, contact.Id);

            await ClientsApi.AssertProblemAsync(found, HttpStatusCode.NotFound, "contact.not-found");
            await ClientsApi.AssertProblemAsync(changed, HttpStatusCode.NotFound, "contact.not-found");
            await ClientsApi.AssertProblemAsync(deleted, HttpStatusCode.NotFound, "contact.not-found");
        }

        using var current = await ContactsApi.GetAsync(client, clientId, kept.Id);
        ContactsApi.AssertSame(kept, await ClientsApi.ReadAsync<ContactResponse>(current));
    }

    [Fact]
    public async Task EveryUseCase_OfADeletedClient_Returns404ClientNotFound()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();
        var created = await ContactsApi.CreateAsync(client, clientId, body);
        using (var deleted = await ClientsApi.DeleteAsync(client, clientId))
        {
            Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        }

        using var listed = await client.GetAsync(ContactsApi.Path(clientId), TestContext.Current.CancellationToken);
        using var found = await ContactsApi.GetAsync(client, clientId, created.Id);
        using var added = await ContactsApi.PostAsync(client, clientId, new ContactBody());
        using var changed = await ContactsApi.ChangeAsync(client, clientId, created.Id, body, created.Version);
        using var removed = await ContactsApi.DeleteAsync(client, clientId, created.Id);

        foreach (var response in new[] { listed, found, added, changed, removed })
        {
            await ClientsApi.AssertProblemAsync(response, HttpStatusCode.NotFound, "client.not-found");
        }
    }

    private static async Task<IReadOnlyList<RecordedChange>> ContactChangesAsync(HttpClient administrator, Guid clientId) =>
        [.. (await ClientsApi.ChangesOfAsync(administrator, clientId)).Where(change => change.EntityType == ContactsApi.ChangeKey)];

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}
