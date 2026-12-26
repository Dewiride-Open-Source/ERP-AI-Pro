using System.Net;
using Dewiride.Erp.BuildingBlocks.Persistence.Auditing.Changes;
using Dewiride.Erp.Modules.Clients.Core.Contacts.Endpoints.Responses;
using Dewiride.Erp.Modules.Clients.Core.Contracts.Contacts;
using Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Clients.Endpoints;
using Dewiride.Erp.Testing;
using Dewiride.Erp.Testing.Authentication;

namespace Dewiride.Erp.Modules.Clients.Core.IntegrationTests.Contacts.Endpoints;

public sealed class ContactCreationTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    [Fact]
    public async Task Create_CompleteContact_AnswersItAtItsLocationAndRecordsItUnderItsClient()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody { Name = " Priya  Nair ", ContactFor = ["agreements", "invoices"], PhoneNumber = "98765 43210" };

        using var response = await ContactsApi.PostAsync(client, clientId, body);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ClientsApi.ReadAsync<ContactResponse>(response);
        Assert.Equal(ContactsApi.Path(clientId, $"/{created.Id}"), response.Headers.Location);
        Assert.Equal(("Priya Nair", "Head of Finance", body.WorkEmail, "+919876543210"), (created.Name, created.JobTitle, created.WorkEmail, created.PhoneNumber));
        Assert.Equal([ContactPurpose.Invoices, ContactPurpose.Agreements], created.ContactFor);
        using var found = await ContactsApi.GetAsync(client, clientId, created.Id);
        ContactsApi.AssertSame(created, await ClientsApi.ReadAsync<ContactResponse>(found));

        var recorded = Assert.Single(await ClientsApi.ChangesOfAsync(client, clientId), change => change.EntityType == ContactsApi.ChangeKey);
        Assert.Equal((ChangeOperation.Created, created.Id, "Priya Nair"), (recorded.Operation, recorded.EntityId, recorded.EntityName));
        Assert.Equal((ClientsApi.ChangeKey, TestUsers.Administrator.ObjectId), (recorded.SubjectType, recorded.ActorId));
        Assert.Contains(new RecordedValue("contactFor", ChangeValueKind.List, null, """["invoices","agreements"]"""), recorded.Changes);
        Assert.Contains(new RecordedValue("workEmail", ChangeValueKind.Text, null, body.WorkEmail), recorded.Changes);
    }

    [Fact]
    public async Task Create_NameAndPhoneNumberAlone_IsAGeneralContact()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);

        using var response = await ContactsApi.PostAsync(client, clientId, new { name = "Front desk", phoneNumber = "020 2612 3456" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await ClientsApi.ReadAsync<ContactResponse>(response);
        Assert.Empty(created.ContactFor);
        Assert.Equal((null, null, "+912026123456"), (created.JobTitle, created.WorkEmail, created.PhoneNumber));
    }

    [Fact]
    public async Task Create_SameKeyTwice_AddsOneContact()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();
        var key = Guid.CreateVersion7().ToString();

        using var first = await ContactsApi.PostAsync(client, clientId, body, key);
        using var again = await ContactsApi.PostAsync(client, clientId, body, key);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (first.StatusCode, again.StatusCode));
        Assert.True(again.Headers.Contains(ClientsApi.IdempotencyReplayedHeader));
        Assert.Single((await ContactsApi.ListAsync(client, clientId)).Items);
    }

    [Fact]
    public async Task Create_EmailOfAnotherContactOfTheClient_Returns409NamingItWhateverTheCase()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();
        await ContactsApi.CreateAsync(client, clientId, body);

        using var response = await ContactsApi.PostAsync(client, clientId, body with { Name = "Rahul Shah", WorkEmail = body.WorkEmail!.ToUpperInvariant() });

        var problem = await ClientsApi.AssertProblemAsync(response, HttpStatusCode.Conflict, "contact.work-email-taken");
        Assert.Contains("Priya Nair", problem.Detail, StringComparison.Ordinal);
        Assert.Single((await ContactsApi.ListAsync(client, clientId)).Items);
    }

    [Fact]
    public async Task Create_SamePersonAtAnotherClient_AddsThemThereToo()
    {
        using var client = Administrator();
        var body = new ContactBody();
        var first = await ContactsApi.CreateAsync(client, await ContactsApi.ClientAsync(client), body);

        var second = await ContactsApi.CreateAsync(client, await ContactsApi.ClientAsync(client), body);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal((first.Name, first.WorkEmail), (second.Name, second.WorkEmail));
    }

    [Fact]
    public async Task Create_OneEmailTwiceAtTheSameMoment_AddsOneContact()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();

        var saves = new[] { ContactsApi.PostAsync(client, clientId, body), ContactsApi.PostAsync(client, clientId, body) };
        using var one = await saves[0];
        using var other = await saves[1];

        var refused = Assert.Single(new[] { one, other }, response => response.StatusCode != HttpStatusCode.Created);
        await ClientsApi.AssertProblemAsync(refused, HttpStatusCode.Conflict, "contact.work-email-taken");
        Assert.Single((await ContactsApi.ListAsync(client, clientId)).Items);
    }

    [Fact]
    public async Task Create_ValueARuleRefuses_Returns400KeyedByItsField()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);
        var body = new ContactBody();

        using var withoutAName = await ContactsApi.PostAsync(client, clientId, body with { Name = null });
        using var blankName = await ContactsApi.PostAsync(client, clientId, body with { Name = "\u00a0\u200a" });
        using var longJobTitle = await ContactsApi.PostAsync(client, clientId, body with { JobTitle = new string('j', 101) });
        using var malformedEmail = await ContactsApi.PostAsync(client, clientId, body with { WorkEmail = "priya.nair" });
        using var malformedNumber = await ContactsApi.PostAsync(client, clientId, body with { PhoneNumber = "12345" });
        using var neither = await ContactsApi.PostAsync(client, clientId, body with { WorkEmail = " ", PhoneNumber = null });
        using var tooManyReasons = await ContactsApi.PostAsync(client, clientId, body with { ContactFor = ["work", "work", "work", "work"] });

        await ClientsApi.AssertInvalidAsync(withoutAName, "request.invalid", "name");
        await ClientsApi.AssertInvalidAsync(blankName, "request.invalid", "name");
        await ClientsApi.AssertInvalidAsync(longJobTitle, "request.invalid", "jobTitle");
        await ClientsApi.AssertInvalidAsync(malformedEmail, "contact.work-email-invalid", "workEmail");
        await ClientsApi.AssertInvalidAsync(malformedNumber, "contact.phone-number-invalid", "phoneNumber");
        await ClientsApi.AssertInvalidAsync(neither, "contact.email-or-phone-required", "phoneNumber");
        await ClientsApi.AssertInvalidAsync(tooManyReasons, "request.invalid", "contactFor");
        Assert.Empty((await ContactsApi.ListAsync(client, clientId)).Items);
    }

    [Fact]
    public async Task Create_ReasonThatDoesNotExist_Returns400Malformed()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);

        using var response = await ContactsApi.PostAsync(client, clientId, new ContactBody { ContactFor = ["billing"] });

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, "request.malformed");
    }

    [Fact]
    public async Task Create_WithoutAnIdempotencyKey_Returns400()
    {
        using var client = Administrator();
        var clientId = await ContactsApi.ClientAsync(client);

        using var response = await client.PostAsJsonAsync(ContactsApi.Path(clientId), new ContactBody(), ClientsApi.Json, TestContext.Current.CancellationToken);

        await ClientsApi.AssertProblemAsync(response, HttpStatusCode.BadRequest, "idempotency.key-missing");
    }

    private HttpClient Administrator() => factory.CreateClient().AsUser(TestUsers.Administrator);
}
